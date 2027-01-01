using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Tests.TestHelpers;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards.CardTexts;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// The cards LH1-1, LH1-2 and so on, each with what happens to it between two refreshes, beside LH1-98 that stays as it is. It
    /// writes their files and says which items a unit holds afterwards when it lists every state but Backlog, on whatever level
    /// the unit is.
    /// </summary>
    internal sealed record CardsThatChange(IReadOnlyList<CardsThatChange.Change> Changes, bool AndThenTheWorkflowFileIsGone = false)
    {
        private const string NeverTouched = "LH1-98";

        private static readonly Change[] ChangesThatHideAnId = [Change.HeaderCannotBeRead, Change.IdIsMistyped, Change.HasTheIdOfAnotherItem];

        /// <summary>What happened to one card since the refresh before.</summary>
        internal enum Change
        {
            None,
            Added,
            Started,
            Deleted,
            LeftTheListedStates,
            StatusIsNotItsLastMove,
            HeaderCannotBeRead,
            IdIsMistyped,
            HasTheIdOfAnotherItem,
            IsInTwoFiles,
        }

        /// <summary>A unit that reads the files: how it refreshes and which items it holds.</summary>
        internal sealed record UnitReadingThem(Action Refresh, Func<IEnumerable<WorkItemBase>> Items);

        public RepositoryInMemory Files { get; } = new();

        /// <summary>
        /// Refreshes a unit before the changes, once after them and once again, and says for made-up cards when it does not hold
        /// what it should.
        /// </summary>
        public static void AreKeptAsTheyShouldBy(Func<CardsThatChange, UnitReadingThem> aUnitReading)
            => SeededProperty.Holds(Some, OneChangeLess, cards => WhatIsWrongWith(aUnitReading(cards), cards));

        /// <summary>A unit that lists every state but Backlog and reads these files.</summary>
        public static TUnit ReadingThem<TUnit>(TUnit unit)
            where TUnit : Unit
        {
            var connection = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.KanbanAsCode };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Repository Url", Value = "https://git.example.test/backlog" });
            unit.Id = 7;
            unit.Name = "Checkout";
            unit.StoredOn = connection;
            unit.DataRetrievalValue = TheWorkflowPath;
            unit.ToDoStates = ["Next"];
            unit.DoingStates = ["Implementation", "Verification"];
            unit.DoneStates = ["Done"];
            return unit;
        }

        public void WriteThemAsBefore()
        {
            Files.Add(TheWorkflowPath, WithHeader($"key: LH1\n{States}", "How we work."));

            // A folder without any card is refused as a whole, so one card is never touched. No unit shows it.
            Files.Add("features/cards/LH1-99.md", ACardText("LH1-99", "backlog"));
            Files.Add($"features/cards/{NeverTouched}.md", ACardText(NeverTouched, "next"));
            foreach (var (_, id) in ChangedCards().Where(card => card.Change != Change.Added))
            {
                Files.Add($"features/cards/{id}.md", ACardText(id, "next"));
            }
        }

        public void MakeTheChanges()
        {
            foreach (var (change, id) in ChangedCards())
            {
                var path = $"features/cards/{id}.md";
                _ = change switch
                {
                    Change.None => Files,
                    Change.Deleted => Files.Remove(path),
                    Change.Added => Files.Add(path, ACardText(id, "next")),
                    Change.Started => Files.Add(path, ACardText(id, "build")),
                    Change.LeftTheListedStates => Files.Add(path, ACardText(id, "backlog")),
                    Change.StatusIsNotItsLastMove => Files.Add(path, ACardText(id, "next").Replace("status: next", "status: done", StringComparison.Ordinal)),
                    Change.HeaderCannotBeRead => Files.Add(path, $"---\nid: [{id}\ntitle: Export a report\n---\n"),
                    Change.IdIsMistyped => Files.Add(path, ACardText($"{id}0", "next")),
                    Change.HasTheIdOfAnotherItem => Files.Add(path, ACardText(NeverTouched, "build")),
                    Change.IsInTwoFiles => Files.Add(path, ACardText(id, "next")).Add($"features/cards/{id}-copy.md", ACardText(id, "build")),
                    _ => throw new ArgumentOutOfRangeException(nameof(change), change, "This test does not know the change."),
                };
            }

            if (AndThenTheWorkflowFileIsGone)
            {
                Files.Remove(TheWorkflowPath);
            }
        }

        public override string ToString()
            => string.Join(Environment.NewLine, [.. Changes.Select((change, index) => $"LH1-{index + 1}: {change}"), AndThenTheWorkflowFileIsGone ? "then the workflow file is gone" : "the workflow file stays"]);

        private static CardsThatChange Some(Random random)
            => new([.. Enumerable.Range(0, random.Next(0, 9)).Select(_ => (Change)random.Next(Enum.GetValues<Change>().Length))], random.Next(8) == 0);

        private static IEnumerable<CardsThatChange> OneChangeLess(CardsThatChange cards)
            => cards.Changes.Select((_, left) => new CardsThatChange([.. cards.Changes.Where((_, index) => index != left)], cards.AndThenTheWorkflowFileIsGone));

        private static string? WhatIsWrongWith(UnitReadingThem unit, CardsThatChange cards)
        {
            cards.WriteThemAsBefore();
            unit.Refresh();
            cards.MakeTheChanges();

            cards.RefreshAfterTheChanges(unit);
            var once = TheItemsOf(unit);
            cards.RefreshAfterTheChanges(unit);
            var twice = TheItemsOf(unit);

            var expected = cards.TheItemsAfterwards();
            return (once == expected, twice == expected) switch
            {
                (true, true) => null,
                (false, _) => $"the unit holds {once}, but it should hold {expected}",
                (true, false) => $"after a second refresh the unit holds {twice}, but it should still hold {expected}",
            };
        }

        private void RefreshAfterTheChanges(UnitReadingThem unit)
        {
            if (AndThenTheWorkflowFileIsGone)
            {
                Assert.That(unit.Refresh, Throws.InstanceOf<KanbanAsCodeReadException>(), "A refresh without the workflow file has to fail.");
                return;
            }

            unit.Refresh();
        }

        private string TheItemsAfterwards()
        {
            var nothingMayLeave = Changes.Any(ChangesThatHideAnId.Contains);
            var items = ChangedCards().Append((Change: Change.None, Id: NeverTouched)).Select(card => (card.Id, State: card.Change switch
            {
                Change.Added when AndThenTheWorkflowFileIsGone => null,
                _ when AndThenTheWorkflowFileIsGone => "Next",
                Change.Started => "Implementation",
                Change.Deleted or Change.LeftTheListedStates => nothingMayLeave ? "Next" : null,
                _ => "Next",
            }));
            return AsText(items.Where(item => item.State is not null).Select(item => (item.Id, item.State!)));
        }

        private static string TheItemsOf(UnitReadingThem unit) => AsText(unit.Items().Select(item => (item.ReferenceId, item.State)));

        private static string AsText(IEnumerable<(string Id, string State)> items)
            => string.Join(", ", items.OrderBy(item => item.Id, StringComparer.Ordinal).Select(item => $"{item.Id} in {item.State}"));

        private IEnumerable<(Change Change, string Id)> ChangedCards() => Changes.Select((change, index) => (change, $"LH1-{index + 1}"));

        private static string ACardText(string id, string state)
            => WithHeader($"id: {id}\ntitle: Export a report\nstatus: {state}\ntransitions:\n  - {{ to: {state}, at: 2026-11-02T09:00:00Z }}");
    }
}
