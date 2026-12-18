using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>
    /// A report shows the metrics its creator ticked, but freezes every metric that applies to its owner, so a
    /// metric ticked later still shows Then as it was. Throughput is the total finished in the window and the
    /// average per day, Then and Now. Nothing finished is a real 0, never a "—": every day of a window has a count.
    ///
    /// Gravity's Then (2-31 Aug 2026) finished 1 and 2 Work Items on alternate days: 45 in 30 days, 1.5 a day.
    /// </summary>
    [TestFixture]
    public class ThroughputAndShownMetricsScenarios : ThenAndNowReportsAtThePortTest
    {
        private const string Throughput = "throughput";
        private const string Total = "total";
        private const string PerDay = "perDay";
        private const string NotInTheCatalog = "velocity";

        private static readonly DateOnly ThenStarts = new(2026, 8, 2);

        private static readonly DateOnly NowStarts = new(2026, 9, 3);

        private static readonly string[] CycleTimeAndThroughput = [CycleTime, Throughput];

        private static readonly string[] OnlyCycleTime = [CycleTime];

        [Test]
        public void A_Team_can_be_reported_on_Cycle_Time_and_Throughput()
        {
            var gravity = ATeam("Team Gravity");

            var templates = TheTypesOfReportFor(gravity);

            Assert.That(MetricKeysOfThenAndNowIn(templates.Value!), Is.SupersetOf(CycleTimeAndThroughput));
        }

        // Then is the 90 days to 31 Jul 2026 (3 May - 31 Jul), Now the last 90 days (5 Jul - 2 Oct): the two
        // overlap by 27 days, and the Work Items finished in those days count on both sides.
        [Test]
        public async Task Higher_Throughput_is_shown_as_the_total_and_the_average_per_day()
        {
            var lightspeed = GivenLightspeedFinishedFiftyTwoWorkItemsInThenAndSixtyFiveInNow();
            var reportId = await GivenTheAdminCreated(lightspeed, AReportShowing([CycleTime, Throughput], new DateOnly(2026, 7, 31), 90));

            var report = TheReport(lightspeed, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ThenValueIn(report, Throughput, Total), Is.EqualTo(Shown(52, 90)));
                Assert.That(ThenValueIn(report, Throughput, PerDay)!.Value, Is.EqualTo(52d / 90).Within(1e-9));
                Assert.That(ThenValueIn(report, Throughput, PerDay)!.SampleSize, Is.EqualTo(90));
                Assert.That(NowValueIn(report, Throughput, Total), Is.EqualTo(Shown(65, 90)));
                Assert.That(NowValueIn(report, Throughput, PerDay)!.Value, Is.EqualTo(65d / 90).Within(1e-9));
                Assert.That(NowValueIn(report, Throughput, PerDay)!.SampleSize, Is.EqualTo(90));
            }
        }

        // Every metric that applies is frozen, ticked or not, so ticking it later still shows Then as it was.
        [Test]
        public async Task A_metric_that_is_not_shown_is_still_frozen()
        {
            var gravity = GivenGravityFinishedOneAndTwoWorkItemsOnAlternateDaysInAugust();

            var reportId = await GivenTheAdminCreated(gravity, ThirtyDaysToTheEndOfAugust([CycleTime]));

            var report = TheReport(gravity, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(report.ShownMetricKeys, Is.EqualTo(OnlyCycleTime));
                Assert.That(ThenValueIn(report, Throughput, Total), Is.EqualTo(Shown(45, 30)));
            }
        }

        [Test]
        public async Task A_report_that_shows_no_metric_is_refused()
        {
            var gravity = ATeam("Team Gravity");

            var refused = await CreateAReport(gravity, ThirtyDaysToTheEndOfAugust([]));

            ThenItIsRefusedFor(refused, ReportRefusalCodes.NoMetricShown);
            ThenTheOwnerHoldsNoReport(gravity);
        }

        [Test]
        public async Task A_metric_that_is_not_in_the_catalog_is_refused()
        {
            var gravity = ATeam("Team Gravity");

            var refused = await CreateAReport(gravity, ThirtyDaysToTheEndOfAugust([CycleTime, NotInTheCatalog]));

            ThenItIsRefusedFor(refused, ReportRefusalCodes.UnknownMetric);
            ThenTheOwnerHoldsNoReport(gravity);
        }

        [Test]
        public async Task A_metric_shown_twice_is_refused()
        {
            var gravity = ATeam("Team Gravity");

            var refused = await CreateAReport(gravity, ThirtyDaysToTheEndOfAugust([Throughput, Throughput]));

            ThenItIsRefusedFor(refused, ReportRefusalCodes.DuplicateMetric);
            ThenTheOwnerHoldsNoReport(gravity);
        }

        [Test]
        public async Task An_older_report_did_not_capture_Throughput()
        {
            var gravity = GivenGravityFinishedOneAndTwoWorkItemsOnAlternateDaysInAugust();
            var reportId = await GivenTheAdminCreated(gravity, ThirtyDaysToTheEndOfAugust([CycleTime]));
            TheStoredPayloadIsReshaped(reportId, payload => WithoutTheCaptureOf(payload, Throughput));

            var report = TheReport(gravity, reportId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(MetricIn(report, Throughput), Is.Null, "a metric the report never captured is not captured, not zero");
                Assert.That(ThenValueIn(report, CycleTime, P85)?.Value, Is.Not.Null);
            }
        }

        // Nothing finished on any day of Then: a real zero, shown like any other count.
        [Test]
        public async Task A_Then_where_nothing_finished_shows_a_real_zero()
        {
            var nova = ATeam("Team Nova");
            var reportId = await GivenTheAdminCreated(nova, ThirtyDaysToTheEndOfAugust([Throughput]));

            TheTeamFinishedPerDay(nova, NowStarts, 1, 1, 1);

            var report = TheReport(nova, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ThenValueIn(report, Throughput, Total), Is.EqualTo(Shown(0, 30)));
                Assert.That(ThenValueIn(report, Throughput, PerDay), Is.EqualTo(Shown(0, 30)));
                Assert.That(NowValueIn(report, Throughput, Total), Is.EqualTo(Shown(3, 30)));
                Assert.That(NowValueIn(report, Throughput, PerDay), Is.EqualTo(Shown(0.1, 30)));
            }
        }

        // --- Steps ---

        private static NewReport AReportShowing(string[] shown, DateOnly thenEnd, int lengthDays)
            => new(ThenAndNow, EngagementStart, shown, new NewThenAndNow(thenEnd, lengthDays, lengthDays));

        private static NewReport ThirtyDaysToTheEndOfAugust(string[] shown) => AReportShowing(shown, new DateOnly(2026, 8, 31), 30);

        /// <summary>
        /// From 3 May to 2 Oct 2026, one Work Item a day on chosen days: 39 from 3 May to 4 Jul, 13 from 5 to 31
        /// Jul, 52 from 1 Aug to 2 Oct - so 52 in Then and 65 in Now.
        /// </summary>
        private ReportOwner GivenLightspeedFinishedFiftyTwoWorkItemsInThenAndSixtyFiveInNow()
        {
            var lightspeed = ATeam(Lightspeed);
            int[] beforeTheOverlap = [.. Enumerable.Range(0, 63).Select(day => day < 39 ? 1 : 0)];
            int[] theOverlap = [.. Enumerable.Range(0, 27).Select(day => day % 2 == 0 && day < 26 ? 1 : 0)];
            int[] afterTheOverlap = [.. Enumerable.Range(0, 63).Select(day => day < 52 ? 1 : 0)];

            TheTeamFinishedPerDay(lightspeed, new DateOnly(2026, 5, 3), [.. beforeTheOverlap, .. theOverlap, .. afterTheOverlap]);
            return lightspeed;
        }

        private ReportOwner GivenGravityFinishedOneAndTwoWorkItemsOnAlternateDaysInAugust()
        {
            var gravity = ATeam("Team Gravity");
            TheTeamFinishedPerDay(gravity, ThenStarts, [.. Enumerable.Range(0, 30).Select(day => day % 2 == 0 ? 1 : 2)]);
            return gravity;
        }
    }
}
