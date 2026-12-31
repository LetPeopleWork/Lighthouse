using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>
    /// The clean-up that runs after every refresh of an upper unit and at every start keeps a Feature only while the
    /// query of a unit returns it, whatever names it as its parent. Everything else is deleted with its remaining work,
    /// its forecasts and its state changes, so it leaves the Team's Features tab and the forecasts. A store that
    /// already holds such leftovers is cleaned by the same run, with no migration.
    /// </summary>
    [TestFixture]
    public class OrphanedFeatureCleanupServiceTests
    {
        private FeatureStore store = null!;
        private int deletedByTheLastRun;

        [SetUp]
        public void SetUp()
        {
            store = new FeatureStore();
        }

        [TearDown]
        public void TearDown()
        {
            store.Dispose();
        }

        [Test]
        public async Task AFeatureInNoUnit_IsDeletedWithItsRemainingWorkForecastAndStateChanges_AndLeavesTheTeamsFeaturesTab()
        {
            var team = await store.ATeam("Team");
            var portfolio = await store.APortfolio("Portfolio");
            await store.AFeature(team, "CURRENT-1", remainingWork: 3, inPortfolios: [portfolio]);
            await store.AFeature(team, "FORMER-1", remainingWork: 5, withAForecast: true);
            await store.TheFeatureMovedThroughStates("FORMER-1", "To Do", "Doing");

            await TheCleanupRuns();

            await TheStoredFeaturesAre("CURRENT-1");
            TheTeamsFeaturesTabShows(team, "CURRENT-1");
            TheTeamsForecastsTakeIn(team, "CURRENT-1");
            await TheRemainingWorkIs(("CURRENT-1", 3));
            await NoForecastOrStateChangeIsLeftOver();
        }

        [Test]
        public async Task ASecondCleanupRightAfterTheFirst_DeletesNothingAndChangesNothing()
        {
            var team = await store.ATeam("Team");
            var portfolio = await store.APortfolio("Portfolio");
            await store.AFeature(team, "CURRENT-1", remainingWork: 3, inPortfolios: [portfolio]);
            await store.AFeature(team, "LEFT-1", remainingWork: 5, withAForecast: true);
            var cleanedStore = await store.CleanedOnce();

            await TheCleanupRuns();

            NothingWasDeleted();
            await TheStoreIsStill(cleanedStore);
        }

        private async Task TheCleanupRuns()
        {
            deletedByTheLastRun = await store.TheCleanup().CleanupAsync();
        }

        private async Task TheStoredFeaturesAre(params string[] references)
        {
            Assert.That(await store.StoredFeatures(), Is.EquivalentTo(references),
                "The Features stored after the clean-up are not the ones expected. " +
                "A Feature is kept only while it is in a unit; any other Feature stays on the Team's Features tab and in the forecasts with stale numbers. " +
                "Make the clean-up delete every Feature that is in no unit, and keep the others.");
        }

        private void TheTeamsFeaturesTabShows(Team team, params string[] references)
        {
            Assert.That(store.TheTeamsFeaturesTab(team), Is.EquivalentTo(references),
                "The Team's Features tab does not show exactly the Features expected after the clean-up. " +
                "A Feature that belongs to no Portfolio must not show there with its old progress. " +
                "Delete such a Feature, with its remaining work, in the clean-up.");
        }

        private void TheTeamsForecastsTakeIn(Team team, params string[] references)
        {
            Assert.That(store.TheFeaturesTheTeamsForecastsTakeIn(team), Is.EquivalentTo(references),
                "The forecasts of the Team still take in a Feature that belongs to no Portfolio, or miss one that does. " +
                "A stranded Feature takes the Team's throughput and pushes the real Features later. " +
                "Delete such a Feature, with its remaining work, in the clean-up.");
        }

        private async Task TheRemainingWorkIs(params (string Feature, int Remaining)[] remainingWork)
        {
            Assert.That(await store.RemainingWork(), Is.EquivalentTo(remainingWork),
                "The remaining work stored after the clean-up is not the remaining work of the Features kept, unchanged. " +
                "Remaining work of a Feature in no Portfolio keeps it on the Team's Features tab and in the forecasts, and the remaining work of a Feature in a Portfolio is what its progress and forecast read. " +
                "Delete the remaining work of every Feature in no Portfolio with the Feature, and leave that of a Feature in a Portfolio as it was.");
        }

        private async Task NoForecastOrStateChangeIsLeftOver()
        {
            Assert.That(await store.ForecastsAndStateChanges(), Is.EqualTo((0, 0)),
                "A forecast or a state change is still stored for a Feature the clean-up deleted. " +
                "What belongs to a Feature that no longer exists is stale data nobody can see or correct. " +
                "Delete the forecasts and the state changes together with the Feature.");
        }

        private void NothingWasDeleted()
        {
            Assert.That(deletedByTheLastRun, Is.Zero,
                "A second clean-up right after the first reported deleted Features. " +
                "The clean-up runs after every refresh and at every start, so a run that finds more to delete on a store it just cleaned would delete kept Features bit by bit. " +
                "Make the rule depend only on the units, so one run leaves nothing for the next.");
        }

        private async Task TheStoreIsStill(StoreSnapshot cleanedStore)
        {
            Assert.That(await store.Snapshot(), Is.EqualTo(cleanedStore),
                "A second clean-up right after the first changed the stored Features or their remaining work. " +
                "Every refresh and start runs the clean-up again, so it must leave a cleaned store as it is. " +
                "Make the rule depend only on the units, so one run leaves nothing for the next.");
        }
    }

    /// <summary>The stored Features by Id with their remaining work; equal when the same Features with the same work are stored.</summary>
    internal sealed record StoreSnapshot(string Features, string RemainingWork);

    /// <summary>
    /// A database of the scenario's own, on SQLite in memory with foreign keys on, as production has them, so deleting a
    /// Feature deletes its remaining work and forecasts. Features are named by their reference.
    /// </summary>
    internal sealed class FeatureStore : IDisposable
    {
        private readonly Mock<ICryptoService> cryptoService = new();
        private readonly Mock<ILogger<LighthouseAppContext>> contextLogger = new();
        private readonly SqliteConnection connection;
        private readonly DbContextOptions<LighthouseAppContext> options;
        private readonly LighthouseAppContext seed;

        public FeatureStore()
        {
            connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            using (var pragma = connection.CreateCommand())
            {
                pragma.CommandText = "PRAGMA foreign_keys = ON";
                pragma.ExecuteNonQuery();
            }

            options = new DbContextOptionsBuilder<LighthouseAppContext>().UseSqlite(connection).Options;
            seed = NewContext();
            seed.Database.EnsureCreated();
        }

        public LighthouseAppContext NewContext() => new(options, cryptoService.Object, contextLogger.Object);

        public async Task<Team> ATeam(string name)
        {
            var team = new Team { Name = name, WorkTrackingSystemConnectionId = (await AConnection(name)).Id };
            seed.Teams.Add(team);
            await seed.SaveChangesAsync();
            return team;
        }

        public async Task<Portfolio> APortfolio(string name)
        {
            var portfolio = new Portfolio { Name = name, WorkTrackingSystemConnectionId = (await AConnection(name)).Id };
            seed.Portfolios.Add(portfolio);
            await seed.SaveChangesAsync();
            return portfolio;
        }

        public Task AFeature(Team team, string reference, int remainingWork, Portfolio[]? inPortfolios = null, string parent = "", bool withAForecast = false)
            => Store(team, reference, remainingWork, inPortfolios ?? [], parent, withAForecast);

        public IOrphanedFeatureCleanupService TheCleanup()
        {
            var services = new ServiceCollection();
            services.AddScoped(_ => NewContext());
            var scopes = services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
            return new OrphanedFeatureCleanupService(scopes, Mock.Of<ILogger<OrphanedFeatureCleanupService>>());
        }

        public async Task<StoreSnapshot> CleanedOnce()
        {
            await TheCleanup().CleanupAsync();
            return await Snapshot();
        }

        public async Task<List<string>> StoredFeatures()
        {
            using var context = NewContext();
            return await context.Features.Select(feature => feature.ReferenceId).ToListAsync();
        }

        public List<string> TheTeamsFeaturesTab(Team team)
        {
            using var context = NewContext();
            return [.. Features(context).FeaturesOfLeafUnit(team.Id).Select(feature => feature.ReferenceId)];
        }

        public List<string> TheFeaturesTheTeamsForecastsTakeIn(Team team)
        {
            using var context = NewContext();
            return [.. Features(context).FeaturesWorkedOnBy([team.Id]).Select(feature => feature.ReferenceId)];
        }

        public async Task<List<(string Feature, int Remaining)>> RemainingWork()
        {
            using var context = NewContext();
            var rows = await context.Set<FeatureWork>()
                .Select(work => new { work.Feature.ReferenceId, work.RemainingWorkItems })
                .ToListAsync();
            return [.. rows.Select(row => (row.ReferenceId, row.RemainingWorkItems))];
        }

        public async Task<(int Forecasts, int StateChanges)> ForecastsAndStateChanges()
        {
            using var context = NewContext();
            return (await context.Set<WhenForecast>().CountAsync(), await context.FeatureStateTransitions.CountAsync());
        }

        public async Task TheFeatureMovedThroughStates(string reference, params string[] states)
        {
            var feature = await seed.Features.SingleAsync(stored => stored.ReferenceId == reference);
            var day = new DateTime(2026, 1, 5, 9, 0, 0, DateTimeKind.Utc);
            for (var step = 1; step < states.Length; step++)
            {
                seed.FeatureStateTransitions.Add(new FeatureStateTransition
                {
                    FeatureId = feature.Id,
                    FromState = states[step - 1],
                    ToState = states[step],
                    TransitionedAt = day.AddDays(step),
                });
            }

            await seed.SaveChangesAsync();
        }

        public async Task<StoreSnapshot> Snapshot()
        {
            using var context = NewContext();
            var features = await context.Features.OrderBy(feature => feature.Id).Select(feature => feature.Id + ":" + feature.ReferenceId).ToListAsync();
            var work = await context.Set<FeatureWork>().OrderBy(row => row.FeatureId).ThenBy(row => row.TeamId)
                .Select(row => row.FeatureId + "/" + row.TeamId + ":" + row.RemainingWorkItems + "/" + row.TotalWorkItems).ToListAsync();
            return new StoreSnapshot(string.Join(", ", features), string.Join(", ", work));
        }

        public void Dispose()
        {
            seed.Dispose();
            connection.Dispose();
        }

        private static FeatureRepository Features(LighthouseAppContext context)
            => new(context, FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>());

        private async Task Store(Team team, string reference, int remainingWork, Portfolio[] portfolios, string parent, bool withAForecast)
        {
            var feature = new Feature(team, remainingWork)
            {
                Name = reference,
                ReferenceId = reference,
                ParentReferenceId = parent,
                Order = "1",
            };
            foreach (var portfolio in portfolios)
            {
                feature.UpperUnits.Add(portfolio);
            }

            seed.Features.Add(feature);
            await seed.SaveChangesAsync();

            if (withAForecast)
            {
                seed.Set<WhenForecast>().Add(new WhenForecast { FeatureId = feature.Id, NumberOfItems = remainingWork });
                await seed.SaveChangesAsync();
            }
        }

        private async Task<WorkTrackingSystemConnection> AConnection(string owner)
        {
            var workTrackingConnection = new WorkTrackingSystemConnection
            {
                Name = $"{owner} Connection",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = "pat",
            };
            seed.WorkTrackingSystemConnections.Add(workTrackingConnection);
            await seed.SaveChangesAsync();
            return workTrackingConnection;
        }
    }
}
