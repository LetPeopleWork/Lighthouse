using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;
using static Lighthouse.Backend.Tests.Modules.WorkItems.Application.CardsThatChange;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// What a unit holds after its card files changed. An item is lost with its whole history when a refresh removes it, so a
    /// refresh removes one only when it knows that its card is gone or in a state the unit does not list.
    /// </summary>
    [TestFixture]
    public class WhatARefreshKeepsTest
    {
        [Test]
        public void AStoredItemLeavesOnlyWhenItsCardIsKnownToBeGone_AndTheSameRefreshAgainChangesNothing()
        {
            AreKeptAsTheyShouldBy(cards =>
            {
                var unit = new UnitWithItsCards(cards);
                return new UnitReadingThem(unit.Refresh, () => unit.Items);
            });
        }

        [Test]
        public void WhatCouldNotBeRead_IsLoggedByEveryRefreshUntilItIsPutRight()
        {
            var cards = new CardsThatChange([Change.StatusIsNotItsLastMove, Change.IdIsMistyped]);
            var unit = new UnitWithItsCards(cards);
            cards.WriteThemAsBefore();
            unit.Refresh();
            unit.TakeTheWarnings();
            cards.MakeTheChanges();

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
            var cards = new CardsThatChange([.. Enumerable.Repeat(Change.StatusIsNotItsLastMove, 22)]);
            var unit = new UnitWithItsCards(cards);
            cards.WriteThemAsBefore();
            cards.MakeTheChanges();

            unit.Refresh();
            var warning = unit.TakeTheWarnings().Single();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(warning.Split("(status differs from its last move)"), Has.Length.EqualTo(21));
            Assert.That(warning, Does.Contain("22 items cannot be read").And.EndsWith("(status differs from its last move) and 2 more"));
        }

        /// <summary>A unit on the lowest level with its stored items in memory.</summary>
        private sealed class UnitWithItsCards
        {
            private readonly List<WorkItem> stored = [];

            private readonly Mock<ILogger> log = new();

            private readonly LeafUnitRefresh refresh;

            private readonly TeamOnItsConnection unit = ReadingThem(new Team()).OnItsConnection();

            private int lastId;

            public UnitWithItsCards(CardsThatChange cards)
            {
                log.Setup(logger => logger.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
                refresh = new WorkItemRefreshTestBuilder()
                    .WithConnector(new KanbanAsCodeConnector(cards.Files, Mock.Of<ICardFolderReader>(), new AllowedCardFolders(Mock.Of<IAllowedFolders>(), Mock.Of<ICardFolderReader>()), Mock.Of<ICryptoService>()))
                    .WithWorkItemRepository(ItemsInMemory())
                    .WithLogger(log.Object)
                    .BuildTeamRefresh();
            }

            public IEnumerable<WorkItem> Items => stored;

            public void Refresh() => refresh.UpdateWorkItemsForTeam(unit).GetAwaiter().GetResult();

            public List<string> TakeTheWarnings()
            {
                List<string> warnings = [.. log.Invocations
                    .Where(call => call.Method.Name == nameof(ILogger.Log) && call.Arguments[0] is LogLevel.Warning)
                    .Select(call => call.Arguments[2].ToString()!)];
                log.Invocations.Clear();
                return warnings;
            }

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
