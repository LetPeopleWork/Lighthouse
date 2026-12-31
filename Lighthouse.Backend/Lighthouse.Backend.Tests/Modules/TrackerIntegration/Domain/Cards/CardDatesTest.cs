using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using Lighthouse.Backend.Tests.TestHelpers;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards.CardTexts;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>
    /// When a card was started and closed follows from its moves and the unit's own lists alone, by the rule every tracker uses.
    /// The expected dates come from a second way to find them, which walks the moves from the end.
    /// </summary>
    [TestFixture]
    public class CardDatesTest
    {
        private static readonly (string Id, string Name)[] States = [("backlog", "Backlog"), ("next", "Next"), ("build", "Implementation"), ("test", "Verification"), ("done", "Done")];

        private static readonly DateTime TheFirstMove = new(2026, 11, 2, 9, 0, 0, DateTimeKind.Utc);

        [Test]
        public void StartedAndClosed_AreTheLastTimesTheCardCameIntoDoingAndDone()
        {
            SeededProperty.Holds(AHistory, OneMoveLess, WhatIsWrongWith);
        }

        private static readonly StateCategories[] TheUsualSplit = [StateCategories.ToDo, StateCategories.ToDo, StateCategories.Doing, StateCategories.Doing, StateCategories.Done];

        private static readonly TestCaseData[] NamedHistories =
        [
            new TestCaseData(new[] { 1, 2, 1, 2, 4 }, new[] { 0, 1, 2, 3, 4 }, 3, 4).SetArgDisplayNames("started again after going back to to do"),
            new TestCaseData(new[] { 1, 2, 4, 2, 4 }, new[] { 0, 1, 2, 3, 4 }, 1, 4).SetArgDisplayNames("done, doing, done"),
            new TestCaseData(new[] { 1, 4 }, new[] { 0, 1 }, null, 1).SetArgDisplayNames("to do straight to done"),
            new TestCaseData(new[] { 1, 2, 4 }, new[] { 0, 1, 1 }, 1, 1).SetArgDisplayNames("two moves at the same time"),
        ];

        [TestCaseSource(nameof(NamedHistories))]
        public void AHistoryWithANameOfItsOwn_HasTheseDates(int[] states, int[] hours, int? started, int? closed)
        {
            var history = new MadeUpHistory([.. states.Zip(hours)], TheUsualSplit);

            var dates = DatesByTheSharedRule(history);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(dates, Is.EqualTo((At(started), At(closed))));
            Assert.That(DatesFromTheEnd(history), Is.EqualTo(dates), "The second way to find the dates must agree, or the test on made-up histories proves nothing.");
        }

        private static MadeUpHistory AHistory(Random random)
        {
            List<(int State, int Hour)> moves = [(random.Next(States.Length), 0)];
            for (var more = random.Next(0, 12); more > 0; more--)
            {
                moves.Add((random.Next(States.Length), moves[^1].Hour + random.Next(0, 4)));
            }

            StateCategories[] split = [.. States.Select(_ => (StateCategories)random.Next((int)StateCategories.ToDo, (int)StateCategories.Done + 1))];
            return new MadeUpHistory(moves, split);
        }

        private static IEnumerable<MadeUpHistory> OneMoveLess(MadeUpHistory history)
            => history.Moves.Count == 1 ? [] : history.Moves.Select((_, index) => history with { Moves = [.. history.Moves.Where((_, other) => other != index)] });

        private static string? WhatIsWrongWith(MadeUpHistory history)
        {
            var (expected, actual) = (DatesFromTheEnd(history), DatesByTheSharedRule(history));
            return expected == actual ? null : $"started and closed are {actual}, but they should be {expected}";
        }

        private static (DateTime? Started, DateTime? Closed) DatesByTheSharedRule(MadeUpHistory history)
        {
            var moves = string.Concat(history.Moves.Select(move => $"  - {{ to: {States[move.State].Id}, at: {At(move.Hour)!.Value.ToString("O", CultureInfo.InvariantCulture)} }}\n"));
            var file = FileAt("features/cards/LH1-1.md", WithHeader($"id: LH1-1\ntitle: A\nstatus: {States[history.Moves[^1].State].Id}\ntransitions:\n{moves}"));
            var card = ((CardVerdict.Accepted)Card.From(file, TheWorkflow())).Card;

            var doing = NamesIn(history, StateCategories.Doing);
            var done = NamesIn(history, StateCategories.Done);
            return (WorkItemCategoryCrossing.LastEntryInto(card.History, doing, done), WorkItemCategoryCrossing.LastEntryInto(card.History, done, []));
        }

        private static (DateTime? Started, DateTime? Closed) DatesFromTheEnd(MadeUpHistory history)
        {
            DateTime? started = null;
            DateTime? closed = null;
            for (var index = history.Moves.Count - 1; index >= 0; index--)
            {
                var into = history.Split[history.Moves[index].State];
                var from = index == 0 ? StateCategories.Unknown : history.Split[history.Moves[index - 1].State];
                if (into == StateCategories.Doing && (from is StateCategories.Unknown or StateCategories.ToDo))
                {
                    started ??= At(history.Moves[index].Hour);
                }

                if (into == StateCategories.Done && from != StateCategories.Done)
                {
                    closed ??= At(history.Moves[index].Hour);
                }
            }

            return (started, closed);
        }

        private static string[] NamesIn(MadeUpHistory history, StateCategories category)
            => [.. States.Where((_, index) => history.Split[index] == category).Select(state => state.Name)];

        private static DateTime? At(int? hour) => hour is null ? null : TheFirstMove.AddHours(hour.Value);

        private sealed record MadeUpHistory(IReadOnlyList<(int State, int Hour)> Moves, StateCategories[] Split)
        {
            public override string ToString()
                => $"{string.Join(" -> ", Moves.Select(move => $"{States[move.State].Name} at hour {move.Hour}"))}, with {string.Join(", ", States.Select((state, index) => $"{state.Name}: {Split[index]}"))}";
        }
    }
}
