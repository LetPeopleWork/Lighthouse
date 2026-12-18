using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;

namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>
    /// Several reports removed in one run, on any mix of Teams and Portfolios. The server finds each report's owner
    /// itself and asks for the caller's right to change it when the run reaches that report; it answers every report:
    /// removed, or not removed with its reason. A report somebody else already removed counts as removed, marked so
    /// it is never counted as this run's deletion. Removal needs no Premium licence.
    /// Who may change an owner is the route's rule and is pinned there; how many reports a run may name, and what
    /// the answer looks like on the wire, are pinned on the controller and the wire contract.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    public class RemoveReportsInBulkScenarios : ThenAndNowReportsAtThePortTest
    {
        private const string TrialRun = "Then & Now — trial run";

        private const string TheQuarter = "Then & Now — the quarter";

        private static readonly string[] OnlyTheQuarter = [TheQuarter];

        private static readonly string[] OnlyTheTrialRun = [TrialRun];

        private TheCallersRights callersRights = null!;

        [SetUp]
        public void EveryOwnerMayBeChanged() => callersRights = new TheCallersRights();

        [Test]
        public async Task A_coach_removes_reports_on_two_Teams_and_a_Portfolio_in_one_go_after_the_Premium_licence_lapsed()
        {
            TheInstanceHasAPremiumLicence();
            var zenith = ATeam("Zenith");
            var gravity = ATeam("Gravity");
            var oceanExplorer = APortfolio("Ocean Explorer");
            var onZenith = await GivenTheAdminCreated(zenith, AReport(TrialRun));
            var onGravity = await GivenTheAdminCreated(gravity, AReport(TrialRun));
            var onOceanExplorer = await GivenTheAdminCreated(oceanExplorer, AReport(TrialRun));
            await GivenTheAdminCreated(zenith, AReport(TheQuarter));
            ThePremiumLicenceLapses();

            var outcomes = await RemoveEach(onZenith, onGravity, onOceanExplorer);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcomes, Is.EqualTo(new[]
                {
                    ReportRemovalOutcome.Removed(onZenith),
                    ReportRemovalOutcome.Removed(onGravity),
                    ReportRemovalOutcome.Removed(onOceanExplorer),
                }));
                Assert.That(ReportNamesIn(TheListOf(zenith)), Is.EqualTo(OnlyTheQuarter));
                Assert.That(ReportNamesIn(TheListOf(gravity)), Is.Empty);
                Assert.That(ReportNamesIn(TheListOf(oceanExplorer)), Is.Empty);
            }
        }

        [Test]
        public async Task A_report_somebody_else_removed_first_counts_as_removed_and_says_it_was_already_gone()
        {
            var zenith = ATeam("Zenith");
            var gravity = ATeam("Gravity");
            var onZenith = await GivenTheAdminCreated(zenith, AReport(TrialRun));
            var onGravity = await GivenTheAdminCreated(gravity, AReport(TrialRun));
            Assert.That(await DeleteTheReport(gravity, onGravity), Is.EqualTo(ReportOutcomeStatus.Done), "another admin of Gravity removes its report first");

            var outcomes = await RemoveEach(onZenith, onGravity);

            Assert.That(outcomes, Is.EqualTo(new[]
            {
                ReportRemovalOutcome.Removed(onZenith),
                ReportRemovalOutcome.Removed(onGravity, ReportRefusalCodes.AlreadyGone),
            }));
        }

        [Test]
        public async Task Losing_Admin_while_the_run_is_under_way_is_answered_for_that_report_alone()
        {
            var zenith = ATeam("Zenith");
            var gravity = ATeam("Gravity");
            var onGravity = await GivenTheAdminCreated(gravity, AReport(TrialRun));
            var onZenith = await GivenTheAdminCreated(zenith, AReport(TrialRun));
            callersRights.WhenTheRunReaches(gravity, () => false);

            var outcomes = await RemoveEach(onGravity, onZenith);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcomes, Is.EqualTo(new[]
                {
                    ReportRemovalOutcome.NotRemoved(onGravity, ReportRefusalCodes.NotAdmin),
                    ReportRemovalOutcome.Removed(onZenith),
                }));
                Assert.That(ReportNamesIn(TheListOf(gravity)), Is.EqualTo(OnlyTheTrialRun));
                Assert.That(ReportNamesIn(TheListOf(zenith)), Is.Empty);
            }
        }

        [Test]
        public async Task A_report_whose_owner_was_deleted_counts_as_already_gone()
        {
            var voyager = ATeam("Voyager");
            var zenith = ATeam("Zenith");
            var onVoyager = await GivenTheAdminCreated(voyager, AReport(TrialRun));
            var onZenith = await GivenTheAdminCreated(zenith, AReport(TrialRun));
            DeleteTheTeam(voyager);

            var outcomes = await RemoveEach(onVoyager, onZenith);

            Assert.That(outcomes, Is.EqualTo(new[]
            {
                ReportRemovalOutcome.Removed(onVoyager, ReportRefusalCodes.AlreadyGone),
                ReportRemovalOutcome.Removed(onZenith),
            }));
        }

        private async Task<IReadOnlyList<ReportRemovalOutcome>> RemoveEach(params int[] reportIds)
            => await RemoveEach(reportIds, callersRights);
    }
}
