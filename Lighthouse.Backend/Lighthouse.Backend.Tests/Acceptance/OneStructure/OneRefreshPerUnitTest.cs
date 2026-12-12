using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using System.Collections.Concurrent;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Startup;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// Every Team and Portfolio refreshes through one refresh per unit, which runs the steps its level needs. On the
    /// upgrade fixture's installation, nobody may see a different number, a different refresh event or a different
    /// order of updates than the two refreshes of today gave. A unit that may not refresh is skipped by one rule and
    /// keeps what it had.
    /// </summary>
    [TestFixture]
    public class OneRefreshPerUnitTest
    {
        private const int Payments = 1;

        private const int Platform = 2;

        private const int Mobile = 3;

        private const int Checkout = 6;

        private const int Roadmap = 7;

        private static readonly int[] EveryTeam = [1, 2, 3, 4, 5];

        private static readonly int[] TheFourPercentiles = [50, 70, 85, 95];

        private static readonly int[] EveryPortfolio = [Checkout, Roadmap];

        private static readonly DateTime LastRefreshedBeforeTheScenario = new(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc);

        private static readonly DateOnly Today = DateOnly.FromDateTime(UnitNumbersRecorder.Now.UtcDateTime);

        [Test]
        public async Task Every_Team_and_Portfolio_shows_the_recorded_numbers_and_publishes_todays_events_in_order_when_refreshed_one_unit_at_a_time()
        {
            using var installation = await GivenTheUpgradeInstallation(premium: true);

            installation.WhenEveryTeamThenEveryPortfolioIsRefreshed();

            installation.ThenEveryNumberIsAsRecorded();
            installation.ThenTheTimelineIs(
            [
                .. EveryTeam.SelectMany(team => new[] { $"queued Team {team}", $"Team {team} data refreshed" }),
                .. EveryPortfolio.SelectMany(portfolio => new[]
                {
                    $"queued Features {portfolio}",
                    $"Portfolio {portfolio} Features refreshed",
                    $"queued Forecasts {portfolio}",
                    $"Portfolio {portfolio} forecasts updated",
                }),
            ]);
        }

        [Test]
        public async Task A_Team_asked_for_again_while_it_refreshes_refreshes_exactly_once_more()
        {
            using var installation = await GivenTheUpgradeInstallation(premium: true);
            installation.GivenTheTeamIsAskedForAgainWhileItRefreshes(Platform);

            installation.WhenTheTeamsAreRefreshed(Platform);

            installation.ThenTheTimelineIs(
            [
                $"queued Team {Platform}",
                $"Team {Platform} data refreshed",
                $"queued Team {Platform}",
                $"Team {Platform} data refreshed",
            ]);
        }

        [Test]
        public async Task A_Team_that_needs_item_types_is_skipped_and_keeps_its_data_while_another_Team_refreshes()
        {
            using var installation = await GivenTheUpgradeInstallation(premium: true);
            var before = installation.GivenTheTeamNeedsItemTypes(Mobile);

            installation.WhenTheTeamsAreRefreshed(Mobile, Payments);

            installation.ThenTheTimelineHoldsNoRefreshOf(Mobile);
            installation.ThenTheTeamKept(Mobile, before);
            installation.ThenTheTeamHasWorkItems(Payments);
        }

        [Test]
        public async Task A_Team_beyond_the_three_Teams_of_the_free_tier_is_skipped_and_keeps_its_data_without_Premium()
        {
            using var installation = await GivenTheUpgradeInstallation(premium: false);
            var before = installation.GivenTheTeamWasLastRefreshedBeforeTheScenario(Payments);

            installation.WhenTheTeamsAreRefreshed(Payments);

            installation.ThenTheTimelineHoldsNoRefreshOf(Payments);
            installation.ThenTheTeamKept(Payments, before);
        }

        /// <summary>
        /// Without Premium a unit is skipped when its level holds more units than the free tier allows (three
        /// Teams, one Portfolio); with Premium, or within the limit, it refreshes. The whole finite domain of the two
        /// levels, both licences and the counts at and just above each limit.
        /// </summary>
        [TestCase(LevelRole.Leaf, false, 3, null)]
        [TestCase(LevelRole.Leaf, false, 4, SkipReason.FreeTierExceeded)]
        [TestCase(LevelRole.Leaf, true, 3, null)]
        [TestCase(LevelRole.Leaf, true, 4, null)]
        [TestCase(LevelRole.FeatureLevel, false, 1, null)]
        [TestCase(LevelRole.FeatureLevel, false, 2, SkipReason.FreeTierExceeded)]
        [TestCase(LevelRole.FeatureLevel, true, 1, null)]
        [TestCase(LevelRole.FeatureLevel, true, 2, null)]
        public void A_unit_refreshes_unless_its_level_holds_more_units_than_the_free_tier_allows_without_Premium(LevelRole role, bool premium, int unitsOnTheLevel, SkipReason? skipped)
        {
            var unit = new UnitView(role == LevelRole.Leaf ? UnitId.ForTeam(4) : UnitId.ForPortfolio(2), "Search", 1);

            var eligibility = UnitRefreshEligibility.For(unit, role, premium, unitsOnTheLevel);

            RefreshEligibility expected = skipped is { } reason ? new RefreshEligibility.Skip(reason) : new RefreshEligibility.Refresh();
            Assert.That(eligibility, Is.EqualTo(expected),
                $"A {role} unit with {unitsOnTheLevel} units on its level and {(premium ? "a" : "no")} Premium licence was answered {eligibility?.ToString() ?? "nothing"}, expected {expected}. The free tier allows three Teams and one Portfolio, and only a level beyond its limit without Premium is skipped. Make the one rule answer this.");
        }

        private static async Task<RefreshedInstallation> GivenTheUpgradeInstallation(bool premium)
        {
            var installation = new RefreshedInstallation(premium);
            await installation.Load();
            return installation;
        }

        /// <summary>The upgrade fixture's installation, composed as the product composes the refresh, with its trackers, clock and random draws pinned.</summary>
        private sealed class RefreshedInstallation : IDisposable
        {
            private readonly QueueThatRunsAtOnce queue = new();

            private readonly UnitEventsSeen seen = new();

            private readonly ServicePortHarness harness;

            public RefreshedInstallation(bool premium)
            {
                harness = new ServicePortHarness(services => Register(services, premium));
                queue.RunIn(harness.NewScope);
                queue.NoteIn(seen);
            }

            public async Task Load()
            {
                using (var scope = harness.NewScope())
                {
                    UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
                }

                using var start = harness.NewScope();
                foreach (var seeder in start.ServiceProvider.GetServices<ISeeder>().OfType<LeafCapacitySeeder>())
                {
                    await seeder.Seed();
                }
            }

            public void GivenTheTeamIsAskedForAgainWhileItRefreshes(int team)
                => seen.WhileTheTeamRefreshes(team, () => Refresh(UnitId.ForTeam(team)));

            public TeamAsStored GivenTheTeamNeedsItemTypes(int team)
                => ChangeTheTeam(team, stored => stored.NeedsItemTypes = true);

            public TeamAsStored GivenTheTeamWasLastRefreshedBeforeTheScenario(int team)
                => ChangeTheTeam(team, _ => { });

            public void WhenEveryTeamThenEveryPortfolioIsRefreshed()
            {
                foreach (var team in EveryTeam)
                {
                    Refresh(UnitId.ForTeam(team));
                }

                foreach (var portfolio in EveryPortfolio)
                {
                    Refresh(UnitId.ForPortfolio(portfolio));
                }
            }

            public void WhenTheTeamsAreRefreshed(params int[] teams)
            {
                foreach (var team in teams)
                {
                    Refresh(UnitId.ForTeam(team));
                }
            }

            public void ThenTheTimelineIs(IReadOnlyList<string> expected)
            {
                Assert.That(seen.Announcements, Is.EqualTo(expected),
                    $"The refresh queued and published:{Environment.NewLine}  {string.Join($"{Environment.NewLine}  ", seen.Announcements)}{Environment.NewLine}expected:{Environment.NewLine}  {string.Join($"{Environment.NewLine}  ", expected)}{Environment.NewLine}A Team is queued as a Team update and publishes its refreshed data once; a Portfolio is queued as a Features update, publishes its refreshed Features, and only then queues its forecast once, which publishes its updated forecasts. A unit asked for again while it refreshes runs once more. Make the one refresh run the steps of the unit's level, as the two refreshes did.");
            }

            public void ThenTheTimelineHoldsNoRefreshOf(int team)
            {
                var refreshed = seen.Announcements.Where(announcement => announcement == $"Team {team} data refreshed").ToList();

                Assert.That(refreshed, Is.Empty,
                    $"Team {team} was skipped, yet its refreshed data was published {refreshed.Count} times. A skipped unit runs none of its level's steps. Ask the one rule before running any step.");
            }

            public void ThenTheTeamKept(int team, TeamAsStored before)
            {
                var now = TheTeamAsStored(team);

                Assert.That(now, Is.EqualTo(before),
                    $"Team {team} was stored as {before} before its refresh was skipped and as {now} after. A skipped unit keeps its Work Items and the time it was last refreshed. Leave it untouched when the rule says skip.");
            }

            public void ThenTheTeamHasWorkItems(int team)
            {
                var stored = TheTeamAsStored(team);

                Assert.That(stored.WorkItems, Is.GreaterThan(0),
                    $"Team {team} holds no Work Items after its refresh. A Team that may refresh reads its Work Items from its tracker. Make the one refresh run the Team's steps.");
            }

            public void ThenEveryNumberIsAsRecorded()
            {
                var differences = ReadTheNumbers().DifferencesFrom(UnitNumbersRecorder.Expected(Installation.UpgradeFixture));

                Assert.That(differences, Is.Empty,
                    $"{differences.Count} numbers of the upgrade fixture are not the ones recorded after every unit was refreshed through the one refresh:{Environment.NewLine}  {string.Join($"{Environment.NewLine}  ", differences)}{Environment.NewLine}Nobody's numbers may change when Teams and Portfolios refresh through one refresh per unit. Make each unit run the steps of its level, in the order of today.");
            }

            public void Dispose() => harness.Dispose();

            private void Refresh(UnitId unit)
            {
                using var scope = harness.NewScope();
                scope.ServiceProvider.GetRequiredService<IUnitRefresh>().TriggerUpdate(unit);
            }

            private TeamAsStored ChangeTheTeam(int team, Action<Team> change)
            {
                using (var scope = harness.NewScope())
                {
                    var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                    var stored = dbContext.Teams.Single(candidate => candidate.Id == team);
                    stored.UpdateTime = LastRefreshedBeforeTheScenario;
                    change(stored);
                    dbContext.SaveChanges();
                }

                return TheTeamAsStored(team);
            }

            private TeamAsStored TheTeamAsStored(int team)
            {
                using var scope = harness.NewScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var stored = dbContext.Teams.AsNoTracking().Single(candidate => candidate.Id == team);
                return new TeamAsStored(stored.UpdateTime, dbContext.WorkItems.Count(item => item.TeamId == team));
            }

            /// <summary>The numbers the expectation file records, read the way the product shows them.</summary>
            private UnitNumbers ReadTheNumbers()
            {
                var lines = new SortedDictionary<string, string>(StringComparer.Ordinal);
                var windowStart = UnitNumbersRecorder.Now.UtcDateTime.Date.AddDays(-89);
                var windowEnd = UnitNumbersRecorder.Now.UtcDateTime.Date;

                using var scope = harness.NewScope();
                var services = scope.ServiceProvider;

                foreach (var team in services.GetRequiredService<IRepository<Team>>().GetAll().OrderBy(team => team.Id).ToList())
                {
                    var unit = $"Team {team.Id} {team.Name}";
                    var metrics = services.GetRequiredService<ITeamMetricsService>();
                    var items = services.GetRequiredService<IWorkItemRepository>().ItemsOfTeam(team.Id).ToList();

                    CountsByType(lines, unit, items.Select(item => item.Type));
                    lines[$"{unit} | throughput over 90 days"] = $"{metrics.GetThroughputForTeam(team, windowStart, windowEnd).Total}";
                    lines[$"{unit} | total Work Item Age"] = $"{metrics.GetTotalWorkItemAge(team, windowEnd)}";
                    lines[$"{unit} | Work Item Age percentiles"] = Percentiles(metrics.GetWorkItemAgePercentilesForTeam(team, windowEnd));
                }

                foreach (var portfolio in services.GetRequiredService<IRepository<Portfolio>>().GetAll().OrderBy(portfolio => portfolio.Id).ToList())
                {
                    var unit = $"Portfolio {portfolio.Id} {portfolio.Name}";
                    var metrics = services.GetRequiredService<IPortfolioMetricsService>();

                    var features = services.GetRequiredService<IFeatureRepository>().EveryFeatureOfPortfolio(portfolio.Id);
                    CountsByType(lines, unit, features.Select(feature => feature.Type));
                    lines[$"{unit} | throughput over 90 days"] = $"{metrics.GetThroughputForPortfolio(portfolio, windowStart, windowEnd).Total}";
                    lines[$"{unit} | total Work Item Age"] = $"{metrics.GetTotalWorkItemAge(portfolio, windowEnd)}";
                    lines[$"{unit} | Work Item Age percentiles"] = Percentiles(metrics.GetWorkItemAgePercentilesForPortfolio(portfolio, windowEnd));

                    var forecasts = services.GetRequiredService<IItemForecastReader>()
                        .ForecastsOf([.. features.Select(feature => feature.Id)], ForecastParts.Completion).GetAwaiter().GetResult();

                    foreach (var feature in features)
                    {
                        lines[$"{unit} | Feature {feature.ReferenceId} When forecast 50/70/85/95"] = string.Join(" ", TheFourPercentiles.Select(forecasts[feature.Id].Completion().GetProbability));
                    }
                }

                return new UnitNumbers(lines);
            }

            private static void CountsByType(SortedDictionary<string, string> lines, string unit, IEnumerable<string> types)
            {
                foreach (var group in types.GroupBy(type => type, StringComparer.Ordinal))
                {
                    lines[$"{unit} | {group.Key} count"] = $"{group.Count()}";
                }
            }

            private static string Percentiles(IEnumerable<PercentileValue> percentiles)
                => string.Join(" ", percentiles.OrderBy(value => value.Percentile).Select(value => $"{value.Percentile}:{value.Value}"));

            private void Register(IServiceCollection services, bool premium)
            {
                services.AddWorkItems();
                services.AddForecasting();
                services.AddPromises();
                services.AddLeafCapacity();
                services.AddDefaultSizeGuess();
                services.AddForecastFingerprint();
                UpgradeFixture.RegisterTheForecastingInstallation(services, Today);

                services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(UnitNumbersRecorder.Now));
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(UnitNumbersRecorder.Now));
                services.AddScoped(_ => premium ? PortDoubles.PremiumLicence() : Mock.Of<ILicenseService>(licence => !licence.CanUsePremiumFeatures()));

                services.AddScoped<TeamRepository>();

                services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
                services.AddScoped<PortfolioRepository>();
                services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
                services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
                services.AddScoped<IRefreshLogStore, RefreshLogStore>();
                services.AddScoped<IUnitReader, UnitReader>();
                services.AddScoped<IUnitStore, UnitStore>();
                services.AddScoped<IRepository<WorkTrackingSystemConnection>, WorkTrackingSystemConnectionRepository>();
                services.AddScoped<ITerminologyStore, TerminologyStore>();
                services.AddScoped<TerminologySeeder>();
                services.AddScoped<ITerminologyService, TerminologyService>();
                services.AddScoped<IRuleEvaluator<Feature>, RuleEvaluator<Feature>>();
                services.AddScoped<IRuleFieldProvider<Feature>, FeatureFieldProvider>();
                services.AddScoped(_ => new Mock<IOAuthCredentialReader>().Object);
                services.AddScoped(_ => new Mock<IConnectionHealthService>().Object);

                services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();
                services.AddSingleton<IDomainEventHandler<TeamDataRefreshed>>(seen);
                services.AddSingleton<IDomainEventHandler<PortfolioFeaturesRefreshed>>(seen);
                services.AddSingleton<IDomainEventHandler<PortfolioForecastsUpdated>>(seen);

                services.AddSingleton<IUpdateQueueService>(queue);
                services.AddSingleton<IUpdateStatusStore>(provider => new InProcessUpdateStatusStore(new ConcurrentDictionary<UpdateKey, UpdateStatus>(), provider.GetRequiredService<ILighthouseClock>()));
                services.AddSingleton<IOrphanedFeatureCleanupService, OrphanedFeatureCleanupService>();
                services.AddSingleton<TeamUpdater>();
                services.AddSingleton<PortfolioUpdater>();
            }
        }

        private sealed record TeamAsStored(DateTime UpdateTime, int WorkItems);
    }
}
