using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Tests.API.Integration.Reports;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>
    /// One configuration, created for several Teams in one run. The run goes Team by Team, in the order asked,
    /// through the same path as the single wizard, and answers every Team: created with its new report, or not
    /// created with one reason from the closed list. The caller's right to change a Team is asked when the run
    /// reaches it, so a Team deleted, or a right lost, while the run is under way is one row, never a failed run.
    /// Running the same creation again makes second copies; nothing is de-duplicated.
    ///
    /// Today in every example is 27 Oct 2026. The quarter's comparison has Then 1 May - 29 Jul 2026 and Now the 90
    /// days to today; the month's has Then 29 Aug - 27 Sep 2026. Team Equinox keeps finished work only since 30 Jul
    /// 2026, so it cannot hold the quarter's Then. How the route reads the request, who may read which owner and
    /// the Community refusal of a whole run are pinned on the wire and in the controller's own test.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    public class CreateForSeveralTeamsScenarios : ThenAndNowReportsAtThePortTest
    {
        private const string Throughput = "throughput";
        private const string Wip = "wip";
        private const string WorkItemAge = "work-item-age";
        private const string TheQuarter = "Then & Now — 90 days to 29 Jul 2026";
        private const string TheMonth = "Then & Now — 30 days to 27 Sep 2026";

        private static readonly DateOnly TodayInTheExamples = new(2026, 10, 27);

        private static readonly DateOnly EquinoxKeepsFinishedWorkSince = new(2026, 7, 30);

        private static readonly string[] EveryMetric = [CycleTime, Throughput, Wip, WorkItemAge];

        private static readonly NewReport TheQuartersComparison = new(ThenAndNow, TheQuarter, EveryMetric, new NewThenAndNow(new DateOnly(2026, 7, 29), 90, 90));

        private static readonly NewReport TheMonthsComparison = new(ThenAndNow, TheMonth, EveryMetric, new NewThenAndNow(new DateOnly(2026, 9, 27), 30, 30));

        private static readonly ReportCreationStatus[] BothCreated = [ReportCreationStatus.Created, ReportCreationStatus.Created];

        private static readonly string[] MembersThatDifferPerOwner = ["id", "ownerId", "concurrencyToken"];

        private readonly ChangesDuringABulkRun duringTheRun = new();

        private TheCallersRights callersRights = null!;

        [SetUp]
        public void SetTheExamplesDay()
        {
            duringTheRun.Forget();
            callersRights = new TheCallersRights();
            TodayIs(TodayInTheExamples);
        }

        protected override void WithTheScenariosStandIns(IServiceCollection services)
        {
            var changes = duringTheRun;
            services.AddScoped<IReportOwnerLookup>(provider => OwnerLookupSeenByABulkRun.Around(ActivatorUtilities.CreateInstance<ReportOwnerLookup>(provider), changes));
        }

        [Test]
        public async Task A_coach_creates_the_same_comparison_for_two_Teams_in_one_go()
        {
            TheInstanceHasAPremiumLicence();
            var zenith = ATeam("Zenith");
            var gravity = ATeam("Gravity");

            var outcomes = await CreateForEach(TheQuartersComparison, callersRights, zenith, gravity);

            var zenithsReport = TheOnlyReportOf(zenith);
            var gravitysReport = TheOnlyReportOf(gravity);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcomes.Select(outcome => outcome.Status), Is.EqualTo(BothCreated));
                Assert.That(outcomes.Select(outcome => (outcome.OwnerLevel, outcome.OwnerId)), Is.EqualTo(new[] { (zenith.Level, zenith.Id), (gravity.Level, gravity.Id) }));
                Assert.That(zenithsReport.Name, Is.EqualTo(TheQuarter));
                Assert.That(gravitysReport.Name, Is.EqualTo(TheQuarter));
                Assert.That(ThenWindowIn(zenithsReport), Is.EqualTo(ThenWindowIn(gravitysReport)));
                Assert.That(NowWindowIn(zenithsReport), Is.EqualTo(NowWindowIn(gravitysReport)));
                Assert.That(ThenWindowIn(zenithsReport), Is.EqualTo(new ReportWindow(new DateOnly(2026, 5, 1), new DateOnly(2026, 7, 29), 90)));
                Assert.That(zenithsReport.ShownMetricKeys, Is.EquivalentTo(EveryMetric));
            }
        }

        // The run must make exactly the report the single wizard makes, so the comparison reads the same whichever way it was set up.
        [Test]
        public async Task Each_report_made_in_bulk_equals_the_one_the_single_wizard_makes_from_the_same_inputs()
        {
            TheInstanceHasAPremiumLicence();
            var zenith = ATeam("Zenith");
            var gravity = ATeam("Gravity");
            TheTeamFinished(zenith, new Finished(new DateOnly(2026, 6, 10), 4), new Finished(new DateOnly(2026, 9, 1), 6));
            TheTeamFinished(gravity, new Finished(new DateOnly(2026, 6, 10), 4), new Finished(new DateOnly(2026, 9, 1), 6));

            await CreateForEach(TheQuartersComparison, callersRights, zenith);
            await GivenTheAdminCreated(gravity, TheQuartersComparison);

            var madeInBulk = WithoutWhatDiffersPerOwner(TheOnlyReportOf(zenith));
            var madeAlone = WithoutWhatDiffersPerOwner(TheOnlyReportOf(gravity));

            Assert.That(madeInBulk, Is.EqualTo(madeAlone));
        }

        [Test]
        public async Task A_Team_whose_kept_history_is_too_short_is_skipped_with_the_day_its_history_starts()
        {
            TheInstanceHasAPremiumLicence();
            var zenith = ATeam("Zenith");
            var gravity = ATeam("Gravity");
            var equinox = ATeamKeepingFinishedWorkSince("Equinox", EquinoxKeepsFinishedWorkSince);
            var whatTheSingleWizardSays = TheTypesOfReportFor(equinox).Value!.EarliestStart;

            var outcomes = await CreateForEach(TheQuartersComparison, callersRights, zenith, gravity, equinox);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcomes.Select(outcome => outcome.Status), Is.EqualTo(new[] { ReportCreationStatus.Created, ReportCreationStatus.Created, ReportCreationStatus.NotCreated }));
                Assert.That(outcomes[2].Code, Is.EqualTo(ReportRefusalCodes.ThenBeforeCutoff));
                Assert.That(outcomes[2].EarliestStart, Is.Not.Null.And.EqualTo(whatTheSingleWizardSays));
                Assert.That(ReportNamesIn(TheListOf(equinox)), Is.Empty);
            }
        }

        [Test]
        public async Task A_run_where_every_Team_is_refused_answers_each_with_its_reason_and_writes_nothing()
        {
            TheInstanceHasAPremiumLicence();
            var equinox = ATeamKeepingFinishedWorkSince("Equinox", EquinoxKeepsFinishedWorkSince);
            var voyager = ATeamKeepingFinishedWorkSince("Voyager", EquinoxKeepsFinishedWorkSince);

            var outcomes = await CreateForEach(TheQuartersComparison, callersRights, equinox, voyager);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcomes.Select(outcome => outcome.Status), Has.All.EqualTo(ReportCreationStatus.NotCreated));
                Assert.That(outcomes.Select(outcome => outcome.Code), Has.All.EqualTo(ReportRefusalCodes.ThenBeforeCutoff));
                Assert.That(outcomes.Select(outcome => outcome.EarliestStart), Has.All.Not.Null);
                Assert.That(StoredReports(), Is.Zero);
            }
        }

        // A Team deleted, an Admin right lost and a licence lapsing while the run is under way each cost one row.
        [Test]
        public async Task Changes_during_the_run_are_refused_owner_by_owner()
        {
            TheInstanceHasAPremiumLicence();
            var zenith = ATeam("Zenith");
            var gravity = ATeam("Gravity");
            var voyager = ATeam("Voyager");
            var lightspeed = ATeam("Lightspeed");
            await GivenTheAdminCreated(lightspeed, TheMonthsComparison);
            callersRights.WhenTheRunReaches(gravity, () => false);
            callersRights.WhenTheRunReaches(voyager, () =>
            {
                DeleteTheTeam(voyager);
                return true;
            });
            callersRights.WhenTheRunReaches(lightspeed, () =>
            {
                ThePremiumLicenceLapses();
                return true;
            });

            var outcomes = await CreateForEach(TheQuartersComparison, callersRights, zenith, gravity, voyager, lightspeed);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcomes.Select(outcome => (outcome.Status, outcome.Code)), Is.EqualTo(new[]
                {
                    (ReportCreationStatus.Created, (string?)null),
                    (ReportCreationStatus.NotCreated, ReportRefusalCodes.NotAdmin),
                    (ReportCreationStatus.NotCreated, ReportRefusalCodes.OwnerNotFound),
                    (ReportCreationStatus.NotCreated, ReportRefusalCodes.ReportCapReached),
                }));
                Assert.That(ReportNamesIn(TheListOf(zenith)), Is.EqualTo(new[] { TheQuarter }));
                Assert.That(ReportNamesIn(TheListOf(gravity)), Is.Empty);
                Assert.That(ReportNamesIn(TheListOf(lightspeed)), Is.EqualTo(new[] { TheMonth }));
            }
        }

        // The Team is gone after the run looked it up, so only the save can find out; that costs its row, not the run.
        [Test]
        public async Task An_owner_deleted_between_lookup_and_save_fails_only_its_own_row()
        {
            TheInstanceHasAPremiumLicence();
            var gravity = ATeam("Gravity");
            var zenith = ATeam("Zenith");
            duringTheRun.RightAfterTheRunLooksUp(ReportOwnerKind.Team, gravity.Id, () => DeleteTheTeam(gravity));

            var outcomes = await CreateForEach(TheQuartersComparison, callersRights, gravity, zenith);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcomes.Select(outcome => (outcome.Status, outcome.Code)),
                    Is.EqualTo(new[] { (ReportCreationStatus.NotCreated, ReportRefusalCodes.NotSaved), (ReportCreationStatus.Created, (string?)null) }));
                Assert.That(ReportNamesIn(TheListOf(zenith)), Is.EqualTo(new[] { TheQuarter }));
                Assert.That(StoredReports(), Is.EqualTo(1));
            }
        }

        [Test]
        public async Task Running_the_same_creation_twice_gives_every_Team_a_second_copy()
        {
            TheInstanceHasAPremiumLicence();
            var zenith = ATeam("Zenith");
            var gravity = ATeam("Gravity");
            await CreateForEach(TheQuartersComparison, callersRights, zenith, gravity);

            var outcomes = await CreateForEach(TheQuartersComparison, callersRights, zenith, gravity);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcomes.Select(outcome => outcome.Status), Is.EqualTo(BothCreated));
                Assert.That(ReportNamesIn(TheListOf(zenith)), Is.EqualTo(new[] { TheQuarter, TheQuarter }));
                Assert.That(ReportNamesIn(TheListOf(gravity)), Is.EqualTo(new[] { TheQuarter, TheQuarter }));
            }
        }

        [Test]
        public async Task A_created_row_names_the_new_report_which_opens_at_its_owner()
        {
            TheInstanceHasAPremiumLicence();
            var zenith = ATeam("Zenith");

            var outcome = (await CreateForEach(TheQuartersComparison, callersRights, zenith)).Single();

            Assert.That(TheReport(zenith, outcome.ReportId ?? -1).Name, Is.EqualTo(TheQuarter));
        }

        [Test]
        public void The_creation_options_offer_the_type_its_metrics_the_window_bounds_and_every_readable_owner()
        {
            var zenith = ATeam("Zenith");
            var oceanExplorer = APortfolio("Ocean Explorer");

            var options = TheCreationOptionsFor(zenith, oceanExplorer);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(options.Today, Is.EqualTo(TodayInTheExamples));
                Assert.That(options.MinimumLengthDays, Is.EqualTo(14));
                Assert.That(options.Templates.Select(template => template.TemplateKey), Is.EqualTo(new[] { ThenAndNow }));
                Assert.That(options.Owners.Select(owner => (owner.OwnerLevel, owner.OwnerId, owner.OwnerName)),
                    Is.EquivalentTo(new[] { (zenith.Level, zenith.Id, "Zenith"), (oceanExplorer.Level, oceanExplorer.Id, "Ocean Explorer") }));
            }
        }

        private ReportOwner ATeamKeepingFinishedWorkSince(string name, DateOnly since)
            => ATeam(name, keepsFinishedItemsForDays: TodayInTheExamples.DayNumber - since.DayNumber);

        private ReportRead TheOnlyReportOf(ReportOwner owner)
            => TheReport(owner, TheListOf(owner).Reports.Single().Id);

        private static string WithoutWhatDiffersPerOwner(ReportRead report)
        {
            var node = JsonSerializer.SerializeToNode(report, JsonSerializerOptions.Web)!.AsObject();
            foreach (var member in MembersThatDifferPerOwner)
            {
                Assert.That(node.Remove(member), Is.True, $"the report carries no {member} to leave out: {node}");
            }

            return node.ToJsonString();
        }

        /// <summary>Whether the caller may change an owner, answered when the run reaches it; by default every owner.</summary>
        private sealed class TheCallersRights : IReportOwnerWriteAccess
        {
            private readonly Dictionary<ReportOwner, Func<bool>> whenReached = [];

            public void WhenTheRunReaches(ReportOwner owner, Func<bool> answer) => whenReached[owner] = answer;

            public Task<bool> MayWriteAsync(ReportOwner owner)
                => Task.FromResult(!whenReached.TryGetValue(owner, out var answer) || answer());
        }
    }
}
