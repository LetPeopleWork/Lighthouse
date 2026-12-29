using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>
    /// An admin deletes a report, and it is gone for everybody. Without a Premium licence each Team or Portfolio
    /// holds one report of each type; the list says when the cap is reached so the page does not have to restate
    /// the rule, and the server refuses a second of the same type. A licence that lapses takes nothing away:
    /// every report stays readable and deletable, and creating waits until none of that type is left. A report
    /// whose Then starts before the oldest finished Work Item the owner still keeps says that it can no longer
    /// be rebuilt, so deleting it can warn first.
    /// </summary>
    [TestFixture]
    public class DeleteAndCommunityCapScenarios : ThenAndNowReportsAtThePortTest
    {
        private const string HandOver = "Then & Now — hand-over";

        private const string SecondExperiment = "Then & Now — second experiment";

        private const string LaterTemplate = "signal";

        private static readonly string[] TheHandOverAlone = [HandOver];

        private static readonly string[] TheEngagementStartAlone = [EngagementStart];

        [Test]
        public async Task An_admin_deletes_a_report_and_it_is_gone_for_everybody()
        {
            TheInstanceHasAPremiumLicence();
            var lightspeed = ATeam(Lightspeed);
            var engagementStart = await GivenTheAdminCreated(lightspeed, AReport());
            await GivenTheAdminCreated(lightspeed, AReport(HandOver));

            var deleted = await DeleteTheReport(lightspeed, engagementStart);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(deleted, Is.EqualTo(ReportOutcomeStatus.Done));
                Assert.That(ReportNamesIn(TheListOf(lightspeed)), Is.EqualTo(TheHandOverAlone));
                Assert.That(AskForTheReport(lightspeed, engagementStart).Status, Is.EqualTo(ReportOutcomeStatus.NotFound));
            }
        }

        [Test]
        public async Task Deleting_through_another_Teams_address_deletes_nothing()
        {
            var lightspeed = ATeam(Lightspeed);
            var zenith = ATeam(Zenith);
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());

            var refused = await DeleteTheReport(zenith, reportId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused, Is.EqualTo(ReportOutcomeStatus.NotFound));
                Assert.That(ReportNamesIn(TheListOf(lightspeed)), Is.EqualTo(TheEngagementStartAlone));
            }
        }

        [Test]
        public async Task Deleting_a_report_twice_finds_nothing_the_second_time()
        {
            var lightspeed = ATeam(Lightspeed);
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());

            var first = await DeleteTheReport(lightspeed, reportId);
            var second = await DeleteTheReport(lightspeed, reportId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(first, Is.EqualTo(ReportOutcomeStatus.Done));
                Assert.That(second, Is.EqualTo(ReportOutcomeStatus.NotFound));
            }
        }

        [Test]
        public async Task Community_keeps_one_Then_and_Now_report_per_Team()
        {
            TheInstanceHasNoPremiumLicence();
            var lightspeed = ATeam(Lightspeed);
            var belowTheCap = TheListOf(lightspeed).CreationBlockedByCap;
            await GivenTheAdminCreated(lightspeed, AReport());

            var atTheCap = TheListOf(lightspeed);
            var refused = await CreateAReport(lightspeed, AReport(HandOver));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(belowTheCap, Is.False);
                Assert.That(atTheCap.CreationBlockedByCap, Is.False, "the place of another type of report is still free");
                Assert.That(atTheCap.CommunityCap, Is.EqualTo(1));
                ThenItIsRefusedFor(refused, ReportRefusalCodes.ReportCapReached);
                Assert.That(ReportNamesIn(TheListOf(lightspeed)), Is.EqualTo(TheEngagementStartAlone));
            }
        }

        // Each type has its own place, so a Team holding a report of a type a later version added can still
        // create its one Then & Now report.
        [Test]
        public async Task A_report_of_another_type_does_not_take_the_Then_and_Now_place()
        {
            TheInstanceHasNoPremiumLicence();
            var lightspeed = ATeam(Lightspeed);
            var later = await GivenTheAdminCreated(lightspeed, AReport());
            TheStoredReportBecomesOfType(later, LaterTemplate);

            var blocked = TheListOf(lightspeed).CreationBlockedByCap;
            var created = await CreateAReport(lightspeed, AReport(HandOver));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(blocked, Is.False);
                Assert.That(created.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"{created.Code}");
            }
        }

        [Test]
        public async Task The_cap_is_per_Team()
        {
            TheInstanceHasNoPremiumLicence();
            var lightspeed = ATeam(Lightspeed);
            var zenith = ATeam(Zenith);
            await GivenTheAdminCreated(lightspeed, AReport());

            var created = await CreateAReport(zenith, AReport());

            Assert.That(created.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"{created.Code}");
        }

        [Test]
        public async Task Premium_creates_as_many_reports_as_it_needs()
        {
            TheInstanceHasAPremiumLicence();
            var lightspeed = ATeam(Lightspeed);
            await GivenFourReports(lightspeed);

            var fifth = await CreateAReport(lightspeed, AReport("Fifth"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(fifth.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"{fifth.Code}");
                Assert.That(TheListOf(lightspeed).CreationBlockedByCap, Is.False);
            }
        }

        [Test]
        public async Task A_lapsed_licence_keeps_every_report_readable_and_deletable_but_stops_creating()
        {
            TheInstanceHasAPremiumLicence();
            var lightspeed = ATeam(Lightspeed);
            var reports = await GivenFourReports(lightspeed);

            ThePremiumLicenceLapses();
            var opened = reports.Select(reportId => AskForTheReport(lightspeed, reportId).Status).ToList();
            var deleted = await DeleteTheReport(lightspeed, reports[0]);
            var afterOneDelete = TheListOf(lightspeed);
            var refused = await CreateAReport(lightspeed, AReport());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(opened, Is.All.EqualTo(ReportOutcomeStatus.Done));
                ThenItIsRefusedFor(refused, ReportRefusalCodes.ReportCapReached);
                Assert.That(deleted, Is.EqualTo(ReportOutcomeStatus.Done));
                Assert.That(afterOneDelete.Reports, Has.Count.EqualTo(3));
                Assert.That(afterOneDelete.CreationBlockedByCap, Is.False, "three reports are above Community's one, and the place of another type of report is still free");
            }
        }

        [Test]
        public async Task Deleting_the_report_frees_its_place_for_a_new_one()
        {
            TheInstanceHasNoPremiumLicence();
            var lightspeed = ATeam(Lightspeed);
            var first = await GivenTheAdminCreated(lightspeed, AReport());

            var deleted = await DeleteTheReport(lightspeed, first);
            var afterDelete = TheListOf(lightspeed).CreationBlockedByCap;
            var created = await CreateAReport(lightspeed, AReport(HandOver));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(deleted, Is.EqualTo(ReportOutcomeStatus.Done));
                Assert.That(afterDelete, Is.False);
                Assert.That(created.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"{created.Code}");
            }
        }

        // Then starts on 2 Oct 2025, the oldest day kept on 2 Oct 2026; a day later it is one day too old.
        [Test]
        public async Task A_Then_older_than_what_the_Team_keeps_says_it_can_no_longer_be_rebuilt()
        {
            var lightspeed = ATeam(Lightspeed);
            var reportId = await GivenTheAdminCreated(lightspeed, AReport(thenEnd: new DateOnly(2025, 12, 30)));
            var onTheDayItWasCreated = TheReport(lightspeed, reportId).ThenAndNow!.ThenRebuildable;

            TodayIs(TodayOnTheInstance.AddDays(1));

            var report = TheReport(lightspeed, reportId);
            var listed = TheListOf(lightspeed).Reports.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(onTheDayItWasCreated, Is.True);
                Assert.That(report.ThenAndNow!.ThenRebuildable, Is.False);
                Assert.That(listed.ThenAndNow?.ThenRebuildable, Is.False,
                    "the list's delete button warns as well, so the list has to know");
            }
        }

        [Test]
        public async Task A_report_of_a_type_this_version_does_not_know_can_still_be_deleted()
        {
            var lightspeed = ATeam(Lightspeed);
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());
            TheStoredReportBecomesOfType(reportId, LaterTemplate);

            var deleted = await DeleteTheReport(lightspeed, reportId);

            Assert.That(deleted, Is.EqualTo(ReportOutcomeStatus.Done));
            ThenTheOwnerHoldsNoReport(lightspeed);
        }

        [Test]
        public async Task A_Portfolio_admin_deletes_its_report()
        {
            var apollo = APortfolio(Apollo);
            var reportId = await GivenTheAdminCreated(apollo, AReport());

            var deleted = await DeleteTheReport(apollo, reportId);

            Assert.That(deleted, Is.EqualTo(ReportOutcomeStatus.Done));
            ThenTheOwnerHoldsNoReport(apollo);
        }

        [Test]
        public async Task Community_keeps_one_Then_and_Now_report_per_Portfolio()
        {
            TheInstanceHasNoPremiumLicence();
            var apollo = APortfolio(Apollo);
            await GivenTheAdminCreated(apollo, AReport());

            var refused = await CreateAReport(apollo, AReport(HandOver));
            var stillListed = TheListOf(apollo);

            using (Assert.EnterMultipleScope())
            {
                ThenItIsRefusedFor(refused, ReportRefusalCodes.ReportCapReached);
                Assert.That(stillListed.CreationBlockedByCap, Is.False, "the place of another type of report is still free");
                Assert.That(ReportNamesIn(stillListed), Is.EqualTo(TheEngagementStartAlone));
            }
        }

        private async Task<List<int>> GivenFourReports(ReportOwner owner)
        {
            var ids = new List<int>();
            foreach (var name in new[] { EngagementStart, HandOver, SecondExperiment, "Fourth" })
            {
                ids.Add(await GivenTheAdminCreated(owner, AReport(name)));
            }

            return ids;
        }
    }
}
