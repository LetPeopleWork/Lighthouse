using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;

namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>
    /// Teams and Portfolios in one bulk creation, on the same windows. Every rule a Team meets in a run, a
    /// Portfolio meets too: a kept history long enough, still there when the run reaches it.
    ///
    /// Today in every example is 27 Oct 2026. The quarter's comparison has Then 1 May - 29 Jul 2026 and Now the 90
    /// days to today. An owner that keeps finished work only since 30 Jul 2026 cannot hold the quarter's Then.
    /// Who may change an owner is the route's rule and is pinned there; what the answer looks like on the wire
    /// is pinned on the wire contract.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    public class PortfoliosJoinTheSelectionScenarios : ThenAndNowReportsAtThePortTest
    {
        private const string TheQuarter = "Then & Now — 90 days to 29 Jul 2026";

        private static readonly DateOnly TodayInTheExamples = new(2026, 10, 27);

        private static readonly DateOnly KeepsFinishedWorkOnlySince = new(2026, 7, 30);

        private static readonly NewReport TheQuartersComparison = new(ThenAndNow, TheQuarter, [CycleTime, "throughput", "wip", "work-item-age"], new NewThenAndNow(new DateOnly(2026, 7, 29), 90, 90));

        private static readonly string[] OnlyTheQuarter = [TheQuarter];

        private TheCallersRights callersRights = null!;

        [SetUp]
        public void SetTheExamplesDay()
        {
            callersRights = new TheCallersRights();
            TodayIs(TodayInTheExamples);
            TheInstanceHasAPremiumLicence();
        }

        [Test]
        public async Task Every_row_names_its_owner_whether_or_not_a_report_was_created_and_a_gone_owner_has_no_name()
        {
            var zenith = ATeam("Zenith");
            var apollo = APortfolioKeepingFinishedWorkSince("Apollo", KeepsFinishedWorkOnlySince);
            var gravity = ATeam("Gravity");
            TheTeamIsDeletedWhenTheRunReaches(gravity);

            var outcomes = await CreateForEach(TheQuartersComparison, callersRights, zenith, apollo, gravity);

            Assert.That(outcomes.Select(outcome => (outcome.Status, outcome.OwnerName)), Is.EqualTo(new[]
            {
                (ReportCreationStatus.Created, "Zenith"),
                (ReportCreationStatus.NotCreated, "Apollo"),
                (ReportCreationStatus.NotCreated, (string?)null),
            }));
        }

        [Test]
        public async Task Teams_and_a_Portfolio_get_the_same_comparison_in_one_run()
        {
            var zenith = ATeam("Zenith");
            var gravity = ATeam("Gravity");
            var oceanExplorer = APortfolio("Ocean Explorer");

            var outcomes = await CreateForEach(TheQuartersComparison, callersRights, zenith, gravity, oceanExplorer);

            var portfoliosReport = TheOnlyReportOf(oceanExplorer);
            var zenithsReport = TheOnlyReportOf(zenith);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcomes.Select(outcome => outcome.Status), Has.All.EqualTo(ReportCreationStatus.Created));
                Assert.That((outcomes[2].OwnerLevel, outcomes[2].OwnerId), Is.EqualTo((oceanExplorer.Level, oceanExplorer.Id)));
                Assert.That(portfoliosReport.Name, Is.EqualTo(TheQuarter));
                Assert.That(ThenWindowIn(portfoliosReport), Is.EqualTo(ThenWindowIn(zenithsReport)));
                Assert.That(NowWindowIn(portfoliosReport), Is.EqualTo(NowWindowIn(zenithsReport)));
            }
        }

        [Test]
        public async Task A_run_of_Portfolios_only_creates_on_each()
        {
            var oceanExplorer = APortfolio("Ocean Explorer");
            var neuroLinkCity = APortfolio("NeuroLink City");

            await CreateForEach(TheQuartersComparison, callersRights, oceanExplorer, neuroLinkCity);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ReportNamesIn(TheListOf(oceanExplorer)), Is.EqualTo(OnlyTheQuarter));
                Assert.That(ReportNamesIn(TheListOf(neuroLinkCity)), Is.EqualTo(OnlyTheQuarter));
            }
        }

        [Test]
        public async Task A_Portfolio_whose_kept_history_is_too_short_is_skipped_with_the_day_its_history_starts()
        {
            var oceanExplorer = APortfolioKeepingFinishedWorkSince("Ocean Explorer", KeepsFinishedWorkOnlySince);
            var zenith = ATeam("Zenith");
            var whatTheSingleWizardSays = TheTypesOfReportFor(oceanExplorer).Value!.EarliestStart;

            var outcomes = await CreateForEach(TheQuartersComparison, callersRights, oceanExplorer, zenith);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcomes[0].Code, Is.EqualTo(ReportRefusalCodes.ThenBeforeCutoff));
                Assert.That(outcomes[0].EarliestStart, Is.EqualTo(KeepsFinishedWorkOnlySince).And.EqualTo(whatTheSingleWizardSays));
                Assert.That(outcomes[1].Status, Is.EqualTo(ReportCreationStatus.Created));
                Assert.That(ReportNamesIn(TheListOf(oceanExplorer)), Is.Empty);
            }
        }

        [Test]
        public async Task A_Portfolio_deleted_while_the_run_is_under_way_is_one_row()
        {
            var oceanExplorer = APortfolio("Ocean Explorer");
            var zenith = ATeam("Zenith");
            callersRights.WhenTheRunReaches(oceanExplorer, () =>
            {
                DeleteThePortfolio(oceanExplorer);
                return true;
            });

            var outcomes = await CreateForEach(TheQuartersComparison, callersRights, oceanExplorer, zenith);

            Assert.That(outcomes.Select(outcome => (outcome.Status, outcome.Code)), Is.EqualTo(new[]
            {
                (ReportCreationStatus.NotCreated, ReportRefusalCodes.OwnerNotFound),
                (ReportCreationStatus.Created, (string?)null),
            }));
        }

        [Test]
        public void Each_owners_history_start_in_the_creation_options_is_the_one_its_single_wizard_names()
        {
            var equinox = ATeam("Equinox", keepsFinishedItemsForDays: KeptDaysSince(KeepsFinishedWorkOnlySince));
            var oceanExplorer = APortfolioKeepingFinishedWorkSince("Ocean Explorer", KeepsFinishedWorkOnlySince);
            var teamsWizard = TheTypesOfReportFor(equinox).Value!.EarliestStart;
            var portfoliosWizard = TheTypesOfReportFor(oceanExplorer).Value!.EarliestStart;

            var starts = TheCreationOptionsFor(equinox, oceanExplorer).Owners.ToDictionary(owner => owner.OwnerName, owner => owner.EarliestStart);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(starts["Equinox"], Is.EqualTo(KeepsFinishedWorkOnlySince).And.EqualTo(teamsWizard));
                Assert.That(starts["Ocean Explorer"], Is.EqualTo(KeepsFinishedWorkOnlySince).And.EqualTo(portfoliosWizard));
            }
        }

        private static int KeptDaysSince(DateOnly since) => TodayInTheExamples.DayNumber - since.DayNumber;

        private ReportOwner APortfolioKeepingFinishedWorkSince(string name, DateOnly since)
        {
            var portfolio = APortfolio(name);
            TheOwnerNowKeepsFinishedWorkFor(portfolio, KeptDaysSince(since));
            return portfolio;
        }

        private void TheTeamIsDeletedWhenTheRunReaches(ReportOwner team)
            => callersRights.WhenTheRunReaches(team, () =>
            {
                DeleteTheTeam(team);
                return true;
            });

        private ReportRead TheOnlyReportOf(ReportOwner owner)
            => TheReport(owner, TheListOf(owner).Reports.Single().Id);
    }
}
