using System.Text.Json.Nodes;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>
    /// A Team admin creates a Then &amp; Now report: Then is the last 90 days ending today, frozen the moment the
    /// report is created, and Now is the same length ending on whatever day the report is read. The first panel
    /// is Cycle Time: the 85th, 70th and 50th percentiles on both sides, each with how many finished Work Items
    /// it rests on. A value with nothing to rest on is a dash with a reason, never 0.
    ///
    /// A report is reached only through its own Team. A report goes when its Team goes. And this version has to
    /// live alongside rows a later version writes, because it is what an instance rolls back to.
    /// </summary>
    [TestFixture]
    public class TeamThenAndNowReportScenarios : ThenAndNowReportsAtThePortTest
    {
        private const string LaterTemplate = "signal";

        private const string DroppedLater = "LS-17";

        private const string NameTooLong = "name-too-long";

        private static readonly int[] LightspeedsCycleTimes = [2, 3, 3, 4, 4, 5, 5, 6, 6, 6, 7, 8, 9, 11, 13, 17, 21, 24, 30, 35];

        private static readonly int[] OctobersQuickerCycleTimes = [3, 4, 4, 5, 6, 7, 9, 12, 14, 15];

        [Test]
        public async Task A_coach_freezes_the_Cycle_Time_of_the_last_ninety_days_for_a_Team()
        {
            var lightspeed = GivenLightspeedFinishedTwentyWorkItemsSinceEarlyJuly();

            var reportId = await GivenTheAdminCreated(lightspeed, AReport());

            var report = TheReport(lightspeed, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(report.Name, Is.EqualTo(EngagementStart));
                Assert.That(report.TemplateKey, Is.EqualTo(ThenAndNow));
                Assert.That(ThenWindowIn(report), Is.EqualTo(NinetyDaysToToday));
                Assert.That(ThenValueIn(report, CycleTime, P85), Is.EqualTo(Shown(21, 20)));
                Assert.That(ThenValueIn(report, CycleTime, P70), Is.EqualTo(Shown(11, 20)));
                Assert.That(ThenValueIn(report, CycleTime, P50), Is.EqualTo(Shown(6, 20)));
                Assert.That(NowValueIn(report, CycleTime, P85), Is.EqualTo(Shown(21, 20)));
                Assert.That(NowValueIn(report, CycleTime, P70), Is.EqualTo(Shown(11, 20)));
                Assert.That(NowValueIn(report, CycleTime, P50), Is.EqualTo(Shown(6, 20)));
            }
        }

        [Test]
        public async Task The_Teams_list_of_reports_names_the_report_with_its_type_and_the_day_it_was_created()
        {
            var lightspeed = GivenLightspeedFinishedTwentyWorkItemsSinceEarlyJuly();
            await GivenTheAdminCreated(lightspeed, AReport());

            var reports = TheReportsListOf(lightspeed).Value!.Reports;

            Assert.That(reports, Has.Count.EqualTo(1));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(reports[0].Name, Is.EqualTo(EngagementStart));
                Assert.That(reports[0].TemplateKey, Is.EqualTo(ThenAndNow));
                Assert.That(reports[0].CreatedOn, Is.EqualTo(TodayOnTheInstance));
            }
        }

        // The wizard's date picker and default name are bounded by the instance's day, never the viewer's clock.
        [Test]
        public void The_types_of_report_offered_name_today_and_the_earliest_day_Then_may_start()
        {
            var lightspeed = ATeam(Lightspeed);

            var templates = TheTypesOfReportFor(lightspeed).Value!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(templates.Today, Is.EqualTo(TodayOnTheInstance));
                Assert.That(templates.EarliestStart, Is.EqualTo(new DateOnly(2025, 10, 2)));
                Assert.That(templates.MinimumLengthDays, Is.EqualTo(14));
                Assert.That(MetricKeysOfThenAndNowIn(templates), Does.Contain(CycleTime));
            }
        }

        [Test]
        public async Task Now_moves_with_the_calendar_while_Then_stays_as_it_was_frozen()
        {
            var lightspeed = GivenLightspeedFinishedTwentyWorkItemsSinceEarlyJuly();
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());

            TodayIs(new DateOnly(2026, 10, 30));
            GivenLightspeedFinishedTenQuickerWorkItemsInOctober(lightspeed);

            var report = TheReport(lightspeed, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ThenWindowIn(report), Is.EqualTo(NinetyDaysToToday));
                Assert.That(NowWindowIn(report), Is.EqualTo(new ReportWindow(new DateOnly(2026, 8, 2), new DateOnly(2026, 10, 30), 90)));
                Assert.That(ThenValueIn(report, CycleTime, P85), Is.EqualTo(Shown(21, 20)));
                Assert.That(ThenValueIn(report, CycleTime, P70), Is.EqualTo(Shown(11, 20)));
                Assert.That(ThenValueIn(report, CycleTime, P50), Is.EqualTo(Shown(6, 20)));
                Assert.That(NowValueIn(report, CycleTime, P85), Is.EqualTo(Shown(12, 10)));
                Assert.That(NowValueIn(report, CycleTime, P70), Is.EqualTo(Shown(9, 10)));
                Assert.That(NowValueIn(report, CycleTime, P50), Is.EqualTo(Shown(6, 10)));
            }
        }

        // Rebuilding Then without LS-17 would give an 85th percentile of 17 days and a 70th of 9, on 19 Work Items,
        // so 21 and 11 on 20 can only be the frozen values.
        [Test]
        public async Task The_frozen_Then_does_not_move_when_the_tracker_later_drops_a_Work_Item()
        {
            var lightspeed = GivenLightspeedFinishedTwentyWorkItemsSinceEarlyJuly();
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());

            TheTrackerNoLongerHolds(DroppedLater);

            var report = TheReport(lightspeed, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ThenValueIn(report, CycleTime, P85), Is.EqualTo(Shown(21, 20)));
                Assert.That(ThenValueIn(report, CycleTime, P70), Is.EqualTo(Shown(11, 20)));
                Assert.That(ThenValueIn(report, CycleTime, P50), Is.EqualTo(Shown(6, 20)));
            }
        }

        // The first reports froze the 85th percentile alone; Then's 70th and 50th were never captured for them.
        [Test]
        public async Task A_report_that_froze_only_the_85th_percentile_says_nothing_of_Thens_70th_and_50th()
        {
            var lightspeed = GivenLightspeedFinishedTwentyWorkItemsSinceEarlyJuly();
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());
            TheStoredPayloadIsReshaped(reportId, payload =>
            {
                WithoutTheCaptureOf(payload, CycleTime, P70);
                WithoutTheCaptureOf(payload, CycleTime, P50);
            });

            var report = TheReport(lightspeed, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ThenValueIn(report, CycleTime, P85), Is.EqualTo(Shown(21, 20)));
                Assert.That(ThenValueIn(report, CycleTime, P70), Is.Null, "never captured is neither a value nor a dash");
                Assert.That(ThenValueIn(report, CycleTime, P50), Is.Null, "never captured is neither a value nor a dash");
                Assert.That(NowValueIn(report, CycleTime, P70), Is.EqualTo(Shown(11, 20)));
                Assert.That(NowValueIn(report, CycleTime, P50), Is.EqualTo(Shown(6, 20)));
            }
        }

        [Test]
        public async Task Thin_data_shows_the_value_with_its_sample_size()
        {
            var pulsar = ATeam("Team Pulsar");
            TheTeamFinished(pulsar,
                new Finished(new DateOnly(2026, 8, 3), 9),
                new Finished(new DateOnly(2026, 8, 20), 18),
                new Finished(new DateOnly(2026, 9, 14), 25));

            var reportId = await GivenTheAdminCreated(pulsar, AReport());

            var report = TheReport(pulsar, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ThenValueIn(report, CycleTime, P85), Is.EqualTo(Shown(18, 3)));
                Assert.That(ThenValueIn(report, CycleTime, P70), Is.EqualTo(Shown(18, 3)));
                Assert.That(ThenValueIn(report, CycleTime, P50), Is.EqualTo(Shown(9, 3)));
            }
        }

        [Test]
        public async Task No_finished_Work_Items_show_a_dash_and_the_reason_never_a_zero()
        {
            var nova = ATeam("Team Nova");

            var reportId = await GivenTheAdminCreated(nova, AReport());

            var report = TheReport(nova, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ThenValueIn(report, CycleTime, P85), Is.EqualTo(Dash(NoFinishedItems)));
                Assert.That(ThenValueIn(report, CycleTime, P70), Is.EqualTo(Dash(NoFinishedItems)));
                Assert.That(ThenValueIn(report, CycleTime, P50), Is.EqualTo(Dash(NoFinishedItems)));
                Assert.That(NowValueIn(report, CycleTime, P85), Is.EqualTo(Dash(NoFinishedItems)));
            }
        }

        [Test]
        public async Task A_report_reached_through_another_Team_is_not_found()
        {
            var lightspeed = GivenLightspeedFinishedTwentyWorkItemsSinceEarlyJuly();
            var zenith = ATeam(Zenith);
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());

            var throughItsOwnTeam = AskForTheReport(lightspeed, reportId);
            var throughZenith = AskForTheReport(zenith, reportId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(throughItsOwnTeam.Status, Is.EqualTo(ReportOutcomeStatus.Done), "it opens through Lightspeed, so the refusal below is about the Team");
                Assert.That(throughZenith.Status, Is.EqualTo(ReportOutcomeStatus.NotFound));
            }
        }

        [Test]
        public void A_report_that_does_not_exist_is_not_found()
        {
            var lightspeed = ATeam(Lightspeed);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheReportsListOf(lightspeed).Status, Is.EqualTo(ReportOutcomeStatus.Done), "the Team's reports can be read at all");
                Assert.That(AskForTheReport(lightspeed, 4711).Status, Is.EqualTo(ReportOutcomeStatus.NotFound));
            }
        }

        [TestCase("")]
        [TestCase("   ")]
        public async Task A_report_without_a_name_is_refused_and_nothing_is_created(string name)
        {
            var lightspeed = ATeam(Lightspeed);

            var refused = await CreateAReport(lightspeed, AReport(name: name));

            ThenItIsRefusedFor(refused, "name-missing");
            ThenTheOwnerHoldsNoReport(lightspeed);
        }

        [Test]
        public async Task A_type_of_report_this_version_does_not_offer_is_refused()
        {
            var lightspeed = ATeam(Lightspeed);

            var refused = await CreateAReport(lightspeed, AReport(templateKey: LaterTemplate));

            ThenItIsRefusedFor(refused, TemplateNotSupported);
            ThenTheOwnerHoldsNoReport(lightspeed);
        }

        // A type this version does not offer is refused as such, whatever else the request lacks.
        [Test]
        public async Task A_type_this_version_does_not_offer_is_refused_as_such_even_without_a_Then_window()
        {
            var lightspeed = ATeam(Lightspeed);

            var refused = await CreateAReport(lightspeed, new NewReport(LaterTemplate, "x", [CycleTime], null));

            ThenItIsRefusedFor(refused, TemplateNotSupported);
            Assert.That(StoredReports(), Is.Zero);
        }

        // Half past one in the morning in the instance's zone is still the previous day in UTC.
        [Test]
        public async Task Then_ending_today_means_the_instances_today_just_after_midnight()
        {
            var lightspeed = GivenLightspeedFinishedTwentyWorkItemsSinceEarlyJuly();
            Clock.SetInstant(new DateTimeOffset(2026, 10, 1, 23, 30, 0, TimeSpan.Zero));

            var today = TheTypesOfReportFor(lightspeed).Value!.Today;
            var reportId = await GivenTheAdminCreated(lightspeed, AReport(thenEnd: today));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(today, Is.EqualTo(TodayOnTheInstance));
                Assert.That(ThenWindowIn(TheReport(lightspeed, reportId)), Is.EqualTo(NinetyDaysToToday));
            }
        }

        // The reports go at the database, so an older version deleting the Team takes them along as well.
        [Test]
        public async Task Deleting_a_Team_deletes_its_reports()
        {
            var lightspeed = GivenLightspeedFinishedTwentyWorkItemsSinceEarlyJuly();
            await GivenTheAdminCreated(lightspeed, AReport());
            var storedBefore = StoredReports();

            DeleteTheTeam(lightspeed);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(storedBefore, Is.EqualTo(1));
                Assert.That(StoredReports(), Is.Zero);
            }
        }

        // An instance rolled back from a later version still holds that version's reports.
        [Test]
        public async Task A_report_of_a_type_this_version_does_not_know_is_listed_but_opening_it_is_refused_never_a_crash()
        {
            var lightspeed = GivenLightspeedFinishedTwentyWorkItemsSinceEarlyJuly();
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());
            TheStoredReportBecomesOfType(reportId, LaterTemplate);

            var listed = TheReportsListOf(lightspeed).Value!.Reports;
            var opened = AskForTheReport(lightspeed, reportId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed.Select(report => report.Name), Is.EqualTo(new[] { EngagementStart }));
                Assert.That(listed.Select(report => report.ThenAndNow), Is.All.Null, "a type this version cannot read carries no Then & Now part");
                Assert.That(opened.Status, Is.EqualTo(ReportOutcomeStatus.Unsupported));
                Assert.That(opened.Code, Is.EqualTo(TemplateNotSupported));
            }
        }

        [Test]
        public async Task A_report_carrying_values_this_version_does_not_know_still_opens()
        {
            var lightspeed = GivenLightspeedFinishedTwentyWorkItemsSinceEarlyJuly();
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());
            TheStoredPayloadIsReshaped(reportId, payload => payload["authorNotes"] = new JsonObject { [CycleTime] = "a note a later version wrote" });

            Assert.That(ThenValueIn(TheReport(lightspeed, reportId), CycleTime, P85), Is.EqualTo(Shown(21, 20)));
        }

        // A window reaching back past the first day the calendar can name is refused before anything is stored,
        // never saved and then crashed on.
        [Test]
        public async Task A_window_longer_than_the_calendar_reaches_is_refused_and_stores_nothing()
        {
            var lightspeed = ATeam(Lightspeed);

            var refused = await CreateAReport(lightspeed, AReport(thenLengthDays: 800_000, nowLengthDays: 800_000));

            ThenItIsRefusedFor(refused, "then-too-long");
            Assert.That(StoredReports(), Is.Zero);
        }

        // The store holds names of up to 200 characters; a longer one is refused, not crashed on.
        [Test]
        public async Task A_name_longer_than_the_store_holds_is_refused_and_stores_nothing()
        {
            var lightspeed = ATeam(Lightspeed);

            var refused = await CreateAReport(lightspeed, AReport(name: new string('n', 201)));

            ThenItIsRefusedFor(refused, NameTooLong);
            Assert.That(StoredReports(), Is.Zero);
        }

        [Test]
        public async Task A_name_as_long_as_the_store_holds_is_created()
        {
            var lightspeed = ATeam(Lightspeed);

            var reportId = await GivenTheAdminCreated(lightspeed, AReport(name: new string('n', 200)));

            Assert.That(TheReport(lightspeed, reportId).Name, Has.Length.EqualTo(200));
        }

        // --- Steps ---

        private const string NoFinishedItems = "no-finished-items";

        private const string TemplateNotSupported = "template-not-supported";

        /// <summary>
        /// Twenty Work Items finished one a day from 6 to 25 Jul 2026, LS-1 to LS-20, taking 2 to 35 days: the
        /// 85th percentile is 21 days (LS-17), the 70th 11 and the 50th 6. All of them fall inside a Then of 90
        /// days ending 2 Oct, and all of them fall out of a Now of 90 days ending 30 Oct.
        /// </summary>
        private ReportOwner GivenLightspeedFinishedTwentyWorkItemsSinceEarlyJuly()
        {
            var lightspeed = ATeam(Lightspeed);
            var firstDay = new DateOnly(2026, 7, 6);

            TheTeamFinished(lightspeed, [.. LightspeedsCycleTimes.Select((took, i) => new Finished(firstDay.AddDays(i), took, $"LS-{i + 1}"))]);
            return lightspeed;
        }

        /// <summary>Ten Work Items finished from 5 to 14 Oct 2026, quicker than Then's: 85th 12, 70th 9, 50th 6.</summary>
        private void GivenLightspeedFinishedTenQuickerWorkItemsInOctober(ReportOwner lightspeed)
        {
            var firstDay = new DateOnly(2026, 10, 5);
            TheTeamFinished(lightspeed, [.. OctobersQuickerCycleTimes.Select((took, i) => new Finished(firstDay.AddDays(i), took))]);
        }
    }
}
