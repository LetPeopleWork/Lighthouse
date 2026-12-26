using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Tests.TestDoubles;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class DailyCountsTest
    {
        private static readonly int[][] NothingFinished = [[], [], []];

        private static readonly int[][] InProgressFromTheStart = [[], [1], [1]];

        private static readonly int[] AgeFromTheStart = [0, 1, 2];

        private static readonly int[] StartedOnTheDayOrBefore = [1, 2, 4];

        private readonly DailyCounts counts = new(new FakeLighthouseClock(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc));

        [Test]
        public void An_item_that_was_never_closed_is_finished_on_no_day()
        {
            var open = new WorkItem { Id = 1, StateCategory = StateCategories.Doing, StartedDate = Day(27) };

            var throughput = counts.GenerateThroughput(Day(27), Day(29), [open]);

            Assert.That(throughput.ItemsPerDay.Select(day => day.Select(item => item.Id).ToArray()).ToArray(), Is.EqualTo(NothingFinished));
        }

        [Test]
        public void Work_in_progress_and_age_count_from_the_start_of_an_item_and_not_from_its_creation()
        {
            var item = new WorkItem { Id = 1, StateCategory = StateCategories.Doing, CreatedDate = Day(20), StartedDate = Day(28) };

            var inProgress = counts.GenerateWorkInProgressByDay(Day(27), Day(29), [item]);
            var age = counts.GenerateTotalWorkItemAgeByDay(Day(27), Day(29), [item]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(inProgress.OrderBy(day => day.Key).Select(day => day.Value.Select(entry => entry.Id).ToArray()).ToArray(),
                    Is.EqualTo(InProgressFromTheStart));
                Assert.That(age.Values, Is.EqualTo(AgeFromTheStart));
            }
        }

        [Test]
        public void An_item_that_is_done_without_a_closing_date_is_in_progress_on_no_day()
        {
            var item = new WorkItem { Id = 1, StateCategory = StateCategories.Done, CreatedDate = Day(20), StartedDate = Day(27) };

            var inProgress = counts.GenerateWorkInProgressByDay(Day(27), Day(29), [item]);

            Assert.That(inProgress.Values.SelectMany(day => day), Is.Empty);
        }

        [Test]
        public void An_item_had_started_by_the_day_it_was_started_or_without_a_start_the_day_it_was_created()
        {
            WorkItem[] items =
            [
                new() { Id = 1, StateCategory = StateCategories.Doing, CreatedDate = Day(20), StartedDate = Day(28) },
                new() { Id = 2, StateCategory = StateCategories.Done, CreatedDate = Day(20), StartedDate = Day(21), ClosedDate = Day(22) },
                new() { Id = 3, StateCategory = StateCategories.Doing, CreatedDate = Day(20), StartedDate = Day(29) },
                new() { Id = 4, StateCategory = StateCategories.Doing, CreatedDate = Day(28) },
                new() { Id = 5, StateCategory = StateCategories.Doing },
            ];

            Assert.That(counts.StartedBy(items, Day(28)).Select(item => item.Id), Is.EqualTo(StartedOnTheDayOrBefore));
        }

        private static DateTime Day(int july) => new(2026, 7, july, 0, 0, 0, DateTimeKind.Utc);
    }
}
