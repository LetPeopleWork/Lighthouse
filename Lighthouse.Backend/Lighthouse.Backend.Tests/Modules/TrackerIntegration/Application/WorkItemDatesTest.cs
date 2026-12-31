using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application
{
    /// <summary>When an item counts as started and closed, for every tracker that tells its state changes.</summary>
    [TestFixture]
    public class WorkItemDatesTest
    {
        private static readonly StateCategoryLists Lists = new(["New"], ["Active"], ["Closed"], []);

        private static readonly TestCaseData[] Histories =
        [
            Row("straight from to do to done", ["New", "Closed"], started: 2, closed: 2),
            Row("done, back to to do and done again without a restart", ["New", "Active", "Closed", "New", "Closed"], started: 2, closed: 5),
            Row("back to to do and from there straight to done", ["New", "Active", "New", "Closed"], started: 4, closed: 4),
            Row("reopened from done to doing", ["New", "Active", "Closed", "Active"], started: 2, closed: null),
            Row("back to to do and started again", ["New", "Active", "New", "Active", "Closed"], started: 4, closed: 5),
            Row("no longer done nor doing", ["New", "Active", "Closed", "New"], started: null, closed: null),
        ];

        /// <summary>The item comes into one state a day, from the first day on.</summary>
        [TestCaseSource(nameof(Histories))]
        public void AnItem_HasTheseDates(string[] states, int? startedOnDay, int? closedOnDay)
        {
            var stateChanges = states.Select((state, index) => new WorkItemStateTransition
            {
                FromState = index == 0 ? string.Empty : states[index - 1],
                ToState = state,
                TransitionedAt = OnDay(index + 1)!.Value,
            }).ToList();

            var dates = WorkItemDates.From(stateChanges, Lists, Lists.CategoryOfRawState(states[^1]));

            Assert.That(dates, Is.EqualTo((OnDay(startedOnDay), OnDay(closedOnDay))));
        }

        private static TestCaseData Row(string name, string[] states, int? started, int? closed)
            => new TestCaseData(states, started, closed).SetArgDisplayNames(name);

        private static DateTime? OnDay(int? day) => day is null ? null : new DateTime(2026, 7, day.Value, 8, 0, 0, DateTimeKind.Utc);
    }
}
