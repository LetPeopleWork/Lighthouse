using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>
    /// Every report on the Teams and Portfolios a caller may read, in one list, each row naming its owner. Which
    /// owners the caller may read is the route's rule and is pinned on the wire; here the list is asked for the
    /// owners the route would pass on. Listing needs no Premium licence, and the instance has none.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    public class EveryReportInOnePlaceScenarios : ThenAndNowReportsAtThePortTest
    {
        private const string TheQuarter = "Then & Now — 90 days to 29 Jul 2026";
        private const string TheMonth = "Then & Now — 30 days to 27 Sep 2026";

        private static readonly NewReport TheQuartersComparison = AReport(TheQuarter, new DateOnly(2026, 7, 29));

        private static readonly NewReport TheMonthsComparison = AReport(TheMonth, new DateOnly(2026, 9, 27), thenLengthDays: 30);

        private static readonly string[] OnlyTheLaterType = ["signals"];

        [Test]
        public async Task A_lead_reads_every_report_with_its_owner_on_a_Community_instance()
        {
            var gravity = ATeam("Gravity");
            var zenith = ATeam("Zenith");
            var oceanExplorer = APortfolio("Ocean Explorer");
            await GivenTheAdminCreated(gravity, TheQuartersComparison);
            await GivenTheAdminCreated(zenith, TheQuartersComparison);
            await GivenTheAdminCreated(oceanExplorer, TheMonthsComparison);

            var every = TheListOfEveryReport(gravity, zenith, oceanExplorer).Reports;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(every.Select(report => (report.Name, report.OwnerName, report.OwnerLevel, report.OwnerId)), Is.EquivalentTo(new[]
                {
                    (TheQuarter, "Gravity", gravity.Level, gravity.Id),
                    (TheQuarter, "Zenith", zenith.Level, zenith.Id),
                    (TheMonth, "Ocean Explorer", oceanExplorer.Level, oceanExplorer.Id),
                }), "each row names its owner's level, id and name beside the report's own name");
                Assert.That(every.Select(report => report.CreatedOn), Has.All.EqualTo(TodayOnTheInstance));
                Assert.That(every.Select(report => report.TemplateKey), Has.All.EqualTo(ThenAndNow));
            }
        }

        [Test]
        public void An_instance_without_reports_answers_an_empty_list_not_a_failure()
        {
            var gravity = ATeam("Gravity");

            Assert.That(TheListOfEveryReport(gravity).Reports, Is.Empty);
        }

        [Test]
        public async Task A_report_of_a_type_this_version_cannot_show_is_still_listed()
        {
            var gravity = ATeam("Gravity");
            var reportId = await GivenTheAdminCreated(gravity, TheQuartersComparison);
            TheStoredReportBecomesOfType(reportId, "signals");

            var every = TheListOfEveryReport(gravity).Reports;

            Assert.That(every.Select(report => report.TemplateKey), Is.EqualTo(OnlyTheLaterType));
        }

        // The removal confirm counts the Thens that can no longer be rebuilt from this list, without opening each report.
        [Test]
        public async Task Each_row_says_whether_its_Then_can_still_be_rebuilt()
        {
            var equinox = ATeam("Equinox");
            var gravity = ATeam("Gravity");
            await GivenTheAdminCreated(equinox, TheQuartersComparison);
            await GivenTheAdminCreated(gravity, TheQuartersComparison);
            TheOwnerNowKeepsFinishedWorkFor(equinox, days: 90);

            var every = TheListOfEveryReport(equinox, gravity).Reports;
            var rebuildable = every.ToDictionary(report => report.OwnerName ?? "", report => report.ThenAndNow?.ThenRebuildable);

            Assert.That(rebuildable, Is.EqualTo(new Dictionary<string, bool?> { ["Equinox"] = false, ["Gravity"] = true }),
                "Equinox now keeps finished work only since 4 Jul 2026, after the quarter's Then starts on 1 May");
        }
    }
}
