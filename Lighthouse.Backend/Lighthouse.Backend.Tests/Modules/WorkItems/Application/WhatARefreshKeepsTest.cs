using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards.CardTexts;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// What a unit holds after its card files changed. An item is lost with its whole history when a refresh removes it, so a
    /// refresh removes one only when it knows that its card is gone or in a state the unit does not list.
    /// </summary>
    [TestFixture]
    public class WhatARefreshKeepsTest
    {
        /// <summary>What happened to one card since the refresh before.</summary>
        public enum Change
        {
            None,
            Added,
            Started,
            Deleted,
            LeftTheListedStates,
            StatusIsNotItsLastMove,
            HeaderCannotBeRead,
            IdIsMistyped,
        }

        private static readonly Change[] ChangesThatHideAnId = [Change.HeaderCannotBeRead, Change.IdIsMistyped];

        [Test]
        public void AStoredItemLeavesOnlyWhenItsCardIsKnownToBeGone_AndTheSameRefreshAgainChangesNothing()
        {
            SeededProperty.Holds(SomeCards, OneChangeLess, WhatIsWrongAfterTheChangesOf);
        }

        [Test]
        public void WhatCouldNotBeRead_IsLoggedByEveryRefreshUntilItIsPutRight()
        {
            var unit = new UnitWithItsCards(new Cards([Change.StatusIsNotItsLastMove, Change.IdIsMistyped]));
            unit.RefreshAsBefore();
            unit.MakeTheChanges();

            unit.Refresh();
            var first = unit.TakeTheWarnings();
            unit.Refresh();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(first, Has.One.Contains("LH1-1 (status differs from its last move)"));
            Assert.That(first, Has.One.Contains("features/cards/LH1-2.md"));
            Assert.That(unit.TakeTheWarnings(), Is.EqualTo(first));
        }

        [Test]
        public void ALongListOfCardsThatCannotBeRead_IsCutInTheLogAndSaysHowManyMoreThereAre()
        {
            var unit = new UnitWithItsCards(new Cards([.. Enumerable.Repeat(Change.StatusIsNotItsLastMove, 22)]));
            unit.MakeTheChanges();

            unit.Refresh();
            var warning = unit.TakeTheWarnings().Single();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(warning.Split("(status differs from its last move)"), Has.Length.EqualTo(21));
            Assert.That(warning, Does.Contain("22 items cannot be read").And.EndsWith("(status differs from its last move) and 2 more"));
        }

        private static Cards SomeCards(Random random)
            => new([.. Enumerable.Range(0, random.Next(1, 6)).Select(_ => (Change)random.Next(Enum.GetValues<Change>().Length))]);

        private static IEnumerable<Cards> OneChangeLess(Cards cards)
            => cards.Changes.Select((_, left) => new Cards([.. cards.Changes.Where((_, index) => index != left)])).Where(fewer => fewer.Changes.Count > 0);

        private static string? WhatIsWrongAfterTheChangesOf(Cards cards)
        {
            var unit = new UnitWithItsCards(cards);
            unit.RefreshAsBefore();
            unit.MakeTheChanges();

            unit.Refresh();
            var once = unit.Items();
            unit.Refresh();
            var twice = unit.Items();

            var expected = ExpectedAfter(cards);
            return (once == expected, twice == expected) switch
            {
                (true, true) => null,
                (false, _) => $"the unit holds {once}, but it should hold {expected}",
                (true, false) => $"after a second refresh the unit holds {twice}, but it should still hold {expected}",
            };
        }

        private static string ExpectedAfter(Cards cards)
        {
            var nothingMayLeave = cards.Changes.Any(ChangesThatHideAnId.Contains);
            var items = cards.Changes.Select((change, index) => (Id: $"LH1-{index + 1}", State: change switch
            {
                Change.Started => "Implementation",
                Change.Deleted or Change.LeftTheListedStates => nothingMayLeave ? "Next" : null,
                _ => "Next",
            }));
            return AsText(items.Where(item => item.State is not null).Select(item => (item.Id, item.State!)));
        }

        private static string AsText(IEnumerable<(string Id, string State)> items)
            => string.Join(", ", items.OrderBy(item => item.Id, StringComparer.Ordinal).Select(item => $"{item.Id} in {item.State}"));

        /// <summary>The cards LH1-1, LH1-2 and so on, each with what happens to it between two refreshes.</summary>
        private sealed record Cards(IReadOnlyList<Change> Changes)
        {
            public override string ToString() => string.Join(Environment.NewLine, Changes.Select((change, index) => $"LH1-{index + 1}: {change}"));
        }

        /// <summary>A unit that lists every state but Backlog, with its files and its stored items in memory.</summary>
        private sealed class UnitWithItsCards
        {
            private readonly Cards cards;

            private readonly RepositoryInMemory files = new();

            private readonly List<WorkItem> stored = [];

            private readonly Mock<ILogger> log = new();

            private readonly LeafUnitRefresh refresh;

            private readonly TeamOnItsConnection unit;

            private int lastId;

            public UnitWithItsCards(Cards cards)
            {
                this.cards = cards;
                files.Add(TheWorkflowPath, WithHeader($"key: LH1\n{States}", "How we work."));

                // A folder without any card is refused as a whole, so one card is never touched. No unit shows it.
                files.Add("features/cards/LH1-99.md", ACardText("LH1-99", "backlog"));

                var connection = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.KanbanAsCode };
                connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Repository Url", Value = "https://git.example.test/backlog" });
                unit = new Team
                {
                    Id = 7,
                    Name = "Checkout",
                    StoredOn = connection,
                    DataRetrievalValue = TheWorkflowPath,
                    ToDoStates = ["Next"],
                    DoingStates = ["Implementation", "Verification"],
                    DoneStates = ["Done"],
                }.OnItsConnection();

                log.Setup(logger => logger.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
                refresh = new WorkItemRefreshTestBuilder()
                    .WithConnector(new KanbanAsCodeConnector(files, Mock.Of<ICryptoService>()))
                    .WithWorkItemRepository(ItemsInMemory())
                    .WithLogger(log.Object)
                    .BuildTeamRefresh();
            }

            public void Refresh() => refresh.UpdateWorkItemsForTeam(unit).GetAwaiter().GetResult();

            public void RefreshAsBefore()
            {
                foreach (var (_, id) in ChangedCards().Where(card => card.Change != Change.Added))
                {
                    files.Add($"features/cards/{id}.md", ACardText(id, "next"));
                }

                Refresh();
                log.Invocations.Clear();
            }

            public void MakeTheChanges()
            {
                foreach (var (change, id) in ChangedCards())
                {
                    var path = $"features/cards/{id}.md";
                    _ = change switch
                    {
                        Change.None => files,
                        Change.Deleted => files.Remove(path),
                        Change.Added => files.Add(path, ACardText(id, "next")),
                        Change.Started => files.Add(path, ACardText(id, "build")),
                        Change.LeftTheListedStates => files.Add(path, ACardText(id, "backlog")),
                        Change.StatusIsNotItsLastMove => files.Add(path, ACardText(id, "next").Replace("status: next", "status: done", StringComparison.Ordinal)),
                        Change.HeaderCannotBeRead => files.Add(path, $"---\nid: [{id}\ntitle: Export a report\n---\n"),
                        Change.IdIsMistyped => files.Add(path, ACardText($"{id}0", "next")),
                        _ => throw new ArgumentOutOfRangeException(nameof(change), change, "This test does not know the change."),
                    };
                }
            }

            public string Items() => AsText(stored.Select(item => (item.ReferenceId, item.State)));

            public List<string> TakeTheWarnings()
            {
                List<string> warnings = [.. log.Invocations
                    .Where(call => call.Method.Name == nameof(ILogger.Log) && call.Arguments[0] is LogLevel.Warning)
                    .Select(call => call.Arguments[2].ToString()!)];
                log.Invocations.Clear();
                return warnings;
            }

            private IEnumerable<(Change Change, string Id)> ChangedCards() => cards.Changes.Select((change, index) => (change, $"LH1-{index + 1}"));

            private static string ACardText(string id, string state)
                => WithHeader($"id: {id}\ntitle: Export a report\nstatus: {state}\ntransitions:\n  - {{ to: {state}, at: 2026-11-02T09:00:00Z }}");

            private IWorkItemRepository ItemsInMemory()
            {
                var items = new Mock<IWorkItemRepository>();
                items.AnswersTeamReadsFrom(stored);
                items.Setup(repository => repository.ItemsWithParent(It.IsAny<string>())).Returns([]);
                items.Setup(repository => repository.Remove(It.IsAny<int>())).Callback((int id) => stored.RemoveAll(item => item.Id == id));
                items.Setup(repository => repository.Add(It.IsAny<WorkItem>())).Callback((WorkItem item) =>
                {
                    item.Id = ++lastId;
                    item.TeamId = unit.Team.Id;
                    stored.Add(item);
                });
                return items.Object;
            }
        }
    }
}
