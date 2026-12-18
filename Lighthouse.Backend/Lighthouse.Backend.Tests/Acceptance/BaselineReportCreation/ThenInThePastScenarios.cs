using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>
    /// Then can end on a day already past and be any length of at least 14 days. Its values are rebuilt once,
    /// from history, at creation - the same values the Metrics tab shows for those dates - and frozen from then
    /// on. A Then that ends after today, is shorter than 14 days, or starts before the oldest finished Work Item
    /// the Team still keeps is refused, and the earliest day it may start is offered with the types of report.
    ///
    /// Windows count calendar days in the instance's zone, both ends included: 90 days ending 31 Jul 2026 are
    /// 3 May to 31 Jul.
    /// </summary>
    [TestFixture]
    public class ThenInThePastScenarios : ThenAndNowReportsAtThePortTest
    {
        private const string ThenBeforeCutoff = "then-before-cutoff";

        private static readonly DateOnly EngagementStarted = new(2026, 8, 1);

        private static readonly DateOnly TheDayBeforeTheEngagement = new(2026, 7, 31);

        private static readonly DateOnly ThenStartsOn = new(2026, 5, 3);

        private static readonly int[] CycleTimesInsideThen = [4, 6, 7, 9, 10, 12, 15, 18, 21, 28];

        [Test]
        public async Task A_coach_freezes_a_Then_that_ended_the_day_before_the_engagement_began()
        {
            var lightspeed = GivenLightspeedFinishedWorkItemsAroundTheEngagementStart();

            var reportId = await GivenTheAdminCreated(lightspeed, ThenOf(90, TheDayBeforeTheEngagement));

            var report = TheReport(lightspeed, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ThenWindowIn(report), Is.EqualTo(new ReportWindow(ThenStartsOn, TheDayBeforeTheEngagement, 90)));
                Assert.That(ThenValueIn(report, CycleTime, P85), Is.EqualTo(Shown(18, 10)));
            }
        }

        // The rebuilt Then and the Metrics tab are read for the same inclusive days and must agree.
        [Test]
        public async Task The_rebuilt_Then_matches_the_Metrics_tab_for_the_same_days()
        {
            var lightspeed = GivenLightspeedFinishedWorkItemsAroundTheEngagementStart();
            var reportId = await GivenTheAdminCreated(lightspeed, ThenOf(90, TheDayBeforeTheEngagement));

            var report = TheReport(lightspeed, reportId);
            var metricsTab = TheMetricsTabCycleTime(lightspeed, ThenStartsOn, TheDayBeforeTheEngagement);

            Assert.That(ThenValueIn(report, CycleTime, P85), Is.EqualTo(Shown(metricsTab.Percentile85, metricsTab.FinishedItems)));
        }

        [Test]
        public async Task A_coach_freezes_a_Then_of_a_custom_length()
        {
            var gravity = ATeam("Team Gravity");

            var reportId = await GivenTheAdminCreated(gravity, ThenOf(45, new DateOnly(2026, 9, 13)));

            Assert.That(ThenWindowIn(TheReport(gravity, reportId)), Is.EqualTo(new ReportWindow(new DateOnly(2026, 7, 31), new DateOnly(2026, 9, 13), 45)));
        }

        // Counting both ends, 1 to 14 Sep is 14 days; a rule that subtracted the dates would call it 13.
        [Test]
        public async Task A_Then_of_exactly_fourteen_days_is_accepted()
        {
            var gravity = ATeam("Team Gravity");

            var reportId = await GivenTheAdminCreated(gravity, ThenOf(14, new DateOnly(2026, 9, 14)));

            Assert.That(ThenWindowIn(TheReport(gravity, reportId)), Is.EqualTo(new ReportWindow(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 14), 14)));
        }

        [TestCase(13)]
        [TestCase(10)]
        [TestCase(0)]
        [TestCase(-30)]
        public async Task A_Then_shorter_than_fourteen_days_is_refused_and_nothing_is_created(int lengthDays)
        {
            var gravity = ATeam("Team Gravity");

            var refused = await CreateAReport(gravity, ThenOf(lengthDays, new DateOnly(2026, 9, 14)));

            ThenItIsRefusedFor(refused, "then-too-short");
            ThenTheOwnerHoldsNoReport(gravity);
        }

        [Test]
        public async Task A_Then_ending_after_today_is_refused()
        {
            var lightspeed = ATeam(Lightspeed);

            var refused = await CreateAReport(lightspeed, ThenOf(90, TodayOnTheInstance.AddDays(1)));

            ThenItIsRefusedFor(refused, "then-ends-in-the-future");
            ThenTheOwnerHoldsNoReport(lightspeed);
        }

        // 90 days ending 15 Nov 2025 start on 18 Aug 2025; the Team keeps finished Work Items from 2 Oct 2025.
        [Test]
        public async Task A_Then_reaching_past_the_data_cutoff_is_refused_and_the_earliest_start_is_offered()
        {
            var lightspeed = ATeam(Lightspeed);

            var refused = await CreateAReport(lightspeed, ThenOf(90, new DateOnly(2025, 11, 15)));

            ThenItIsRefusedFor(refused, ThenBeforeCutoff);
            ThenTheOwnerHoldsNoReport(lightspeed);
            Assert.That(TheTypesOfReportFor(lightspeed).Value!.EarliestStart, Is.EqualTo(new DateOnly(2025, 10, 2)));
        }

        [Test]
        public async Task A_Then_starting_on_the_oldest_kept_day_is_accepted()
        {
            var lightspeed = ATeam(Lightspeed);

            var reportId = await GivenTheAdminCreated(lightspeed, ThenOf(90, new DateOnly(2025, 12, 30)));

            Assert.That(ThenWindowIn(TheReport(lightspeed, reportId)), Is.EqualTo(new ReportWindow(new DateOnly(2025, 10, 2), new DateOnly(2025, 12, 30), 90)));
        }

        // The cutoff is the Team's own setting, so a Team that keeps 180 days cannot reach back to April's 4th.
        [Test]
        public async Task The_earliest_start_follows_how_long_the_Team_keeps_finished_Work_Items()
        {
            var gravity = ATeam("Team Gravity", keepsFinishedItemsForDays: 180);

            var templates = TheTypesOfReportFor(gravity).Value!;
            var refused = await CreateAReport(gravity, ThenOf(14, new DateOnly(2026, 4, 17)));

            Assert.That(templates.EarliestStart, Is.EqualTo(new DateOnly(2026, 4, 5)));
            ThenItIsRefusedFor(refused, ThenBeforeCutoff);
        }

        // A Team set to keep every finished Work Item has no oldest kept day, so Then may start on any day.
        [Test]
        public async Task A_Team_that_keeps_every_finished_Work_Item_has_no_earliest_start()
        {
            var pulsar = ATeam("Team Pulsar", keepsFinishedItemsForDays: 0);

            var templates = TheTypesOfReportFor(pulsar).Value!;
            var reportId = await GivenTheAdminCreated(pulsar, ThenOf(90, new DateOnly(2024, 6, 30)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(templates.EarliestStart, Is.Null);
                Assert.That(ThenWindowIn(TheReport(pulsar, reportId)), Is.EqualTo(new ReportWindow(new DateOnly(2024, 4, 2), new DateOnly(2024, 6, 30), 90)));
            }
        }

        // History that fills in later - a sync that brings an older finished Work Item - is not rebuilt into Then.
        [Test]
        public async Task Later_views_read_the_frozen_Then_not_a_rebuild()
        {
            var lightspeed = GivenLightspeedFinishedWorkItemsAroundTheEngagementStart();
            var reportId = await GivenTheAdminCreated(lightspeed, ThenOf(90, TheDayBeforeTheEngagement));

            TheTeamFinished(lightspeed, new Finished(new DateOnly(2026, 6, 15), 40), new Finished(new DateOnly(2026, 6, 16), 45));

            Assert.That(ThenValueIn(TheReport(lightspeed, reportId), CycleTime, P85), Is.EqualTo(Shown(18, 10)));
        }

        // --- Steps ---

        private static NewReport ThenOf(int lengthDays, DateOnly endsOn) => AReport(thenEnd: endsOn, thenLengthDays: lengthDays, nowLengthDays: lengthDays);

        /// <summary>
        /// Ten Work Items finished inside 3 May - 31 Jul 2026 (85th percentile 18 days), plus one finished the
        /// day before that window and one the day after it, each slow enough to move the 85th percentile if a
        /// window were drawn a day too wide.
        /// </summary>
        private ReportOwner GivenLightspeedFinishedWorkItemsAroundTheEngagementStart()
        {
            var lightspeed = ATeam(Lightspeed);

            TheTeamFinished(lightspeed, [.. CycleTimesInsideThen.Select((took, i) => new Finished(ThenStartsOn.AddDays(7 * i + 1), took))]);
            TheTeamFinished(lightspeed,
                new Finished(ThenStartsOn.AddDays(-1), 60),
                new Finished(EngagementStarted, 50));

            return lightspeed;
        }
    }
}
