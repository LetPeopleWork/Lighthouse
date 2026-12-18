using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application.Metrics;

namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>
    /// A Portfolio has Reports too: the same catalog and the same panels, over its Features rather than a Team's
    /// Work Items. Nobody reaches one through another owner's address - another Portfolio's, or a Team's that
    /// carries the same number. A report goes when its Portfolio goes.
    /// </summary>
    [TestFixture]
    public class PortfolioThenAndNowReportScenarios : ThenAndNowReportsAtThePortTest
    {
        private const string Arrivals = "arrivals";

        private const string NoFinishedItems = "no-finished-items";

        private static readonly string[] AllFourMetrics = [CycleTime, ThroughputReportMetric.MetricKey, "wip", "work-item-age"];

        [Test]
        public async Task A_Portfolio_admin_creates_a_Then_and_Now_report_about_its_Features()
        {
            var apollo = GivenApolloFinishedThreeFeaturesInThen();

            var reportId = await GivenTheAdminCreated(apollo, AllFourOverNinetyDays());

            var report = TheReport(apollo, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(report.OwnerLevel, Is.EqualTo(LevelId.Portfolio.Id), "the report names the Portfolios' level as its owner's");
                Assert.That(report.OwnerId, Is.EqualTo(apollo.Id));
                Assert.That(ThenWindowIn(report), Is.EqualTo(NinetyDaysToToday));
                Assert.That(ThenValueIn(report, CycleTime, P85), Is.EqualTo(Shown(34, 3)));
                Assert.That(report.ThenAndNow!.Metrics.Keys, Is.SupersetOf(AllFourMetrics), "every shown metric has its panel");
            }
        }

        [Test]
        public void A_Portfolio_can_be_reported_on_every_offered_metric()
        {
            var apollo = APortfolio(Apollo);

            var templates = TheTypesOfReportFor(apollo).Value!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(MetricKeysOfThenAndNowIn(templates), Is.EquivalentTo([.. AllFourMetrics, Arrivals]));
                Assert.That(templates.EarliestStart, Is.EqualTo(new DateOnly(2025, 10, 2)));
            }
        }

        [Test]
        public async Task A_Portfolio_with_no_finished_Features_shows_a_dash_and_the_reason()
        {
            var orion = APortfolio("Project Orion");

            var reportId = await GivenTheAdminCreated(orion, AllFourOverNinetyDays());

            Assert.That(ThenValueIn(TheReport(orion, reportId), CycleTime, P85), Is.EqualTo(Dash(NoFinishedItems)));
        }

        [Test]
        public async Task A_report_reached_through_another_Portfolios_address_is_not_found()
        {
            var apollo = GivenApolloFinishedThreeFeaturesInThen();
            var orion = APortfolio("Project Orion");
            var reportId = await GivenTheAdminCreated(apollo, AllFourOverNinetyDays());

            var throughApollo = AskForTheReport(apollo, reportId);
            var throughOrion = AskForTheReport(orion, reportId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(throughApollo.Status, Is.EqualTo(ReportOutcomeStatus.Done), "it opens through Apollo, so the refusal below is about the Portfolio");
                Assert.That(throughOrion.Status, Is.EqualTo(ReportOutcomeStatus.NotFound));
            }
        }

        // Units of every level share one numbering, so the address is built: it is the Team's number on the Portfolios' level.
        [Test]
        public async Task A_Teams_report_cannot_be_reached_through_a_Portfolio_address_carrying_the_Teams_number()
        {
            var lightspeed = ATeam(Lightspeed);
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());

            var throughTheTeam = AskForTheReport(lightspeed, reportId);
            var throughAPortfolio = AskForTheReport(new ReportOwner(UnitId.ForPortfolio(lightspeed.Id)), reportId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(throughTheTeam.Status, Is.EqualTo(ReportOutcomeStatus.Done), "it opens through Lightspeed, so the refusal below is about the level");
                Assert.That(throughAPortfolio.Status, Is.EqualTo(ReportOutcomeStatus.NotFound));
            }
        }

        // The reports go at the database, so an older version deleting the Portfolio takes them along as well.
        [Test]
        public async Task Deleting_a_Portfolio_deletes_its_reports()
        {
            var apollo = GivenApolloFinishedThreeFeaturesInThen();
            await GivenTheAdminCreated(apollo, AllFourOverNinetyDays());
            var storedBefore = StoredReports();

            DeleteThePortfolio(apollo);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(storedBefore, Is.EqualTo(1));
                Assert.That(StoredReports(), Is.Zero);
            }
        }

        // --- Steps ---

        private static NewReport AllFourOverNinetyDays()
            => new(ThenAndNow, EngagementStart, AllFourMetrics, new NewThenAndNow(TodayOnTheInstance, 90, null));

        /// <summary>Three Features finished between 5 Jul and 2 Oct 2026, taking 20, 34 and 51 days: the 85th percentile is 34.</summary>
        private ReportOwner GivenApolloFinishedThreeFeaturesInThen()
        {
            var apollo = APortfolio(Apollo);
            ThePortfolioFinished(apollo,
                new Finished(new DateOnly(2026, 7, 20), 20),
                new Finished(new DateOnly(2026, 8, 25), 34),
                new Finished(new DateOnly(2026, 9, 28), 51));
            return apollo;
        }
    }
}
