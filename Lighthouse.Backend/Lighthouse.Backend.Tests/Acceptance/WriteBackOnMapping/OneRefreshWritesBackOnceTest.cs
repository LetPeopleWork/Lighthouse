using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Acceptance.WriteBackOnMapping
{
    /// <summary>
    /// One refresh round works out every mapped value it can and reaches the tracker at most once, and a value the
    /// tracker accepted becomes the stored copy, so the next round finds nothing to write.
    /// </summary>
    [TestFixture]
    public class OneRefreshWritesBackOnceTest
    {
        private const string Item = "PROJ-1";

        private RefreshesThatWriteBack refreshes = null!;

        [SetUp]
        public void SetUp() => refreshes = new RefreshesThatWriteBack();

        [TearDown]
        public void TearDown() => refreshes.Dispose();

        [Test]
        public async Task One_scheduled_refresh_of_an_upper_unit_reaches_the_tracker_once()
        {
            var unit = AnUpperUnitWithAnOutOfDateItem(Item);

            await refreshes.TheScheduledRefreshRuns(unit);

            ThenTheTrackerWasWrittenOnceWithBothValuesOf(Item);
        }

        [Test]
        public async Task A_value_written_in_one_execution_is_not_written_again_by_the_next()
        {
            var unit = AnUpperUnitWithAnOutOfDateItem(Item);

            await refreshes.TheScheduledRefreshRuns(unit);
            await refreshes.TheForecastRefreshRunsOnItsOwn(unit);

            ThenTheTrackerWasWrittenTo(times: 1);
        }

        [Test]
        public async Task An_azure_devops_upper_unit_flushes_through_the_same_seam()
        {
            var unit = AnUpperUnitWithAnOutOfDateItem("42", WorkTrackingSystems.AzureDevOps);

            await refreshes.TheScheduledRefreshRuns(unit);

            ThenTheTrackerWasWrittenOnceWithBothValuesOf("42");
        }

        [Test]
        public async Task A_flush_that_throws_leaves_the_refresh_round_finished()
        {
            var unit = AnUpperUnitWithAnOutOfDateItem(Item);
            refreshes.TheTrackerIsUnreachable();

            await refreshes.TheScheduledRefreshRuns(unit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refreshes.TheRoundOfWasRecorded(unit), Is.True,
                    "A flush failure must not abort the refresh round - the round still has to be recorded.");
                Assert.That(refreshes.Logs.ContainsMessageFragment("Update completed | Portfolio 'Checkout'"), Is.True,
                    "A round whose flush failed still has to say how it went.");
            }
        }

        [Test]
        public async Task A_refresh_of_a_leaf_unit_takes_part_in_the_same_collection_and_flush()
        {
            var unit = refreshes.ALeafUnitWhoseItemAgeIsWrittenBack();
            refreshes.AWorkItemWhoseStoredAgeIsOutOfDate(unit, "STORY-1", ageInDays: 4);

            await refreshes.TheScheduledRefreshRuns(unit);

            ThenTheTrackerWasWrittenTo(times: 1);
            var written = refreshes.Writes.Single().Single(update => update.WorkItemId == "STORY-1");
            Assert.That(refreshes.TheStoredValueOf("STORY-1", unit.FieldId), Is.EqualTo(written.Value));
        }

        [Test]
        public async Task A_write_the_tracker_refused_leaves_that_field_as_it_was_and_keeps_the_accepted_one()
        {
            var unit = AnUpperUnitWithAnOutOfDateItem(Item);
            refreshes.RefusedField = RefreshesThatWriteBack.FieldReference;

            await refreshes.TheScheduledRefreshRuns(unit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refreshes.TheStoredValueOf(Item, unit.SizeFieldId), Is.EqualTo(RefreshesThatWriteBack.StaleSize),
                    "A write the tracker refused must never update the local copy.");
                Assert.That(refreshes.TheStoredValueOf(Item, unit.ForecastFieldId), Is.EqualTo(TheDateDaysFromToday(10)),
                    "A field the tracker accepted becomes the stored copy, even when a sibling field in the same flush failed.");
            }
        }

        [Test]
        public async Task A_forecast_that_genuinely_moved_is_still_written()
        {
            var unit = AnUpperUnitWithAnOutOfDateItem(Item);
            await refreshes.TheScheduledRefreshRuns(unit);

            refreshes.TheForecastRunCompletesIn(11);
            await refreshes.TheForecastRefreshRunsOnItsOwn(unit);

            Assert.That(refreshes.Writes, Is.Not.Empty, "Nothing reached the tracker at all.");
            Assert.That(
                refreshes.Writes[^1].Any(update => update.WorkItemId == Item && update.TargetFieldReference == RefreshesThatWriteBack.ForecastFieldReference && update.Value == TheDateDaysFromToday(11)),
                Is.True,
                $"A forecast that genuinely moved must still be written. Writes: {refreshes.DescribeWrites()}");
        }

        [Test]
        public async Task Two_refreshes_in_a_row_reach_the_tracker_once_each_and_the_second_carries_only_what_moved()
        {
            var unit = AnUpperUnitWithAnOutOfDateItem(Item);
            await refreshes.TheScheduledRefreshRuns(unit);
            ThenTheTrackerWasWrittenOnceWithBothValuesOf(Item);

            refreshes.TheForecastRunCompletesIn(11);
            await refreshes.TheScheduledRefreshRuns(unit);

            ThenTheTrackerWasWrittenTo(times: 2);
            ThenTheLastWriteCarriedExactly((Item, RefreshesThatWriteBack.ForecastFieldReference, TheDateDaysFromToday(11)));
        }

        [Test]
        public async Task A_write_that_did_not_arrive_changes_no_stored_value_and_the_next_refresh_sends_all_of_it()
        {
            var unit = AnUpperUnitWithAnOutOfDateItem(Item);
            refreshes.TheTrackerIsUnreachable();

            await refreshes.TheScheduledRefreshRuns(unit);

            ThenTheTrackerWasWrittenTo(times: 1);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refreshes.TheStoredValueOf(Item, unit.SizeFieldId), Is.EqualTo(RefreshesThatWriteBack.StaleSize),
                    "A write the tracker never accepted must leave the local copy exactly as it was.");
                Assert.That(refreshes.TheStoredValueOf(Item, unit.ForecastFieldId), Is.EqualTo(RefreshesThatWriteBack.StaleForecast),
                    "A write the tracker never accepted must leave the local copy exactly as it was.");
            }

            refreshes.TheTrackerIsReachableAgain();
            await refreshes.TheScheduledRefreshRuns(unit);

            ThenTheTrackerWasWrittenTo(times: 2);
            ThenTheLastWriteCarriedExactly(BothValuesOf(Item));
        }

        private static string TheDateDaysFromToday(int days)
            => TestToday.FrozenNow.UtcDateTime.Date.AddDays(days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private UpperUnitThatWritesBack AnUpperUnitWithAnOutOfDateItem(string referenceId, WorkTrackingSystems system = WorkTrackingSystems.Jira)
        {
            var unit = refreshes.AnUpperUnitWhoseSizeAndForecastAreWrittenBack(system);
            refreshes.AnItemWhoseStoredSizeAndForecastAreBothOutOfDate(unit, referenceId, size: 5);
            refreshes.TheForecastRunCompletesIn(10);

            return unit;
        }

        private void ThenTheTrackerWasWrittenTo(int times)
            => Assert.That(refreshes.Writes, Has.Count.EqualTo(times),
                $"The refresh reached the tracker {refreshes.Writes.Count} time(s): {refreshes.DescribeWrites()}");

        private void ThenTheTrackerWasWrittenOnceWithBothValuesOf(string referenceId)
        {
            ThenTheTrackerWasWrittenTo(times: 1);
            ThenTheLastWriteCarriedExactly(BothValuesOf(referenceId));
        }

        private void ThenTheLastWriteCarriedExactly(params (string Item, string Field, string Value)[] expected)
            => Assert.That(
                refreshes.Writes[^1].Select(update => (update.WorkItemId, update.TargetFieldReference, update.Value)),
                Is.EquivalentTo(expected),
                $"One flush must carry what both passes worked out and nothing else. Writes: {refreshes.DescribeWrites()}");

        private static (string Item, string Field, string Value)[] BothValuesOf(string referenceId)
            =>
            [
                (referenceId, RefreshesThatWriteBack.FieldReference, "5"),
                (referenceId, RefreshesThatWriteBack.ForecastFieldReference, TheDateDaysFromToday(10)),
            ];
    }
}
