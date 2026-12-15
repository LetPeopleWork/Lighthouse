using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Services.Implementation.BackgroundServices.Update
{
    /// <summary>
    /// The refresh history row of a Team says how many of the Team's Work Items the refresh was holding when it
    /// finished, which is not the number stored: a skipped refresh holds only what was loaded in it, and a refresh
    /// that removed Work Items no longer holds them. An operator compares these numbers across refreshes, so the
    /// number must not change when the Team stops reaching its Work Items directly.
    /// </summary>
    [TestFixture]
    public class TeamUpdaterLogsTheTrackedItemCountTest
    {
        private ServicePortHarness harness = null!;

        private TeamUpdater updater = null!;

        private Func<IServiceProvider, Task>? queuedRefresh;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            harness = new ServicePortHarness(RegisterTheTeamRefresh);

            var queue = new Mock<IUpdateQueueService>();
            queue
                .Setup(service => service.EnqueueUpdate(It.IsAny<UpdateType>(), It.IsAny<int>(), It.IsAny<Func<IServiceProvider, Task>>()))
                .Callback((UpdateType _, int _, Func<IServiceProvider, Task> work) => queuedRefresh = work);

            using var scope = harness.NewScope();
            updater = new TeamUpdater(
                NullLogger<TeamUpdater>.Instance,
                scope.ServiceProvider.GetRequiredService<IServiceScopeFactory>(),
                queue.Object,
                new FakeTimeProvider(TestToday.FrozenNow));
        }

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            updater.Dispose();
            harness.Dispose();
        }

        [Test]
        public async Task The_refresh_history_counts_the_Work_Items_the_skipped_refresh_holds_of_the_Team_rather_than_those_stored_when_the_Team_reads_no_item_types()
        {
            var team = GivenATeamWithStoredWorkItems("Payments", 5, readsNoItemTypes: true);
            var otherTeam = GivenATeamWithStoredWorkItems("Platform", 2, readsNoItemTypes: false);

            await WhenTheTeamIsRefreshedWhileItsRefreshHolds(team, storedOfTheTeam: 2, newOfTheTeam: 1, storedOfTheOtherTeam: 1, otherTeam);

            ThenTheRefreshHistoryOfTheTeamCounts(team, 3,
                "the skipped refresh held two stored Work Items of the Team and one new one not yet stored, out of five stored, and one Work Item of another Team");
        }

        [Test]
        public async Task The_refresh_history_counts_the_Work_Items_the_Team_holds_after_its_data_update_rather_than_those_stored_when_the_update_removed_one()
        {
            var team = GivenATeamWithStoredWorkItems("Payments", 5, readsNoItemTypes: false);

            await WhenTheTeamIsRefreshed(team);

            ThenTheRefreshHistoryOfTheTeamCounts(team, 3,
                "the data update loaded three of the Team's five stored Work Items, added one, removed one of those it loaded and saved, so it holds three and five are stored");
        }

        [Test]
        public void A_Team_reaches_its_Work_Items_only_from_the_Work_Item_side_of_the_model()
        {
            using var scope = harness.NewScope();
            var model = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Model;
            var team = model.FindEntityType(typeof(Team))!;
            var workItem = model.FindEntityType(typeof(WorkItem))!;

            var fromTheTeam = team.GetNavigations().Where(navigation => navigation.TargetEntityType == workItem).Select(navigation => navigation.Name)
                .Concat(team.GetSkipNavigations().Where(navigation => navigation.TargetEntityType == workItem).Select(navigation => navigation.Name))
                .ToList();
            var fromTheWorkItem = workItem.GetNavigations()
                .Where(navigation => navigation.TargetEntityType == team)
                .Select(navigation => $"{navigation.Name} by {string.Join(", ", navigation.ForeignKey.Properties.Select(property => property.Name))}")
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(fromTheTeam, Is.Empty,
                    $"The model still lets a Team reach its Work Items through {string.Join(", ", fromTheTeam)}. Why it matters: Organisation set-up then holds a way into the Work Items context, which the ownership rules forbid. How to fix: map the relationship from the Work Item side only, with no navigation on the Team.");
                Assert.That(string.Join("; ", fromTheWorkItem), Is.EqualTo("Team by TeamLevelId, TeamId"),
                    $"A Work Item reaches its Team through [{string.Join("; ", fromTheWorkItem)}], not through Team by TeamLevelId, TeamId. Why it matters: the Work Items context keeps its reference to the Team, and the stored foreign key must not move. How to fix: keep the Work Item's Team navigation over (TeamLevelId, TeamId) when the Team side goes.");
            }
        }

        // --- Given ---

        private int GivenATeamWithStoredWorkItems(string name, int storedWorkItems, bool readsNoItemTypes)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var team = new Team
            {
                Name = name,
                NeedsItemTypes = readsNoItemTypes,
                StoredOn = new WorkTrackingSystemConnection { Name = $"{name} tracker", WorkTrackingSystem = WorkTrackingSystems.Csv },
            };
            dbContext.Teams.Add(team);
            dbContext.SaveChanges();

            for (var number = 1; number <= storedWorkItems; number++)
            {
                dbContext.WorkItems.Add(AWorkItemOf(team.Id, $"{name}-{number}"));
            }

            dbContext.SaveChanges();

            return team.Id;
        }

        // --- When ---

        private async Task WhenTheTeamIsRefreshedWhileItsRefreshHolds(int teamId, int storedOfTheTeam, int newOfTheTeam, int storedOfTheOtherTeam, int otherTeamId)
            => await RefreshInAScopeThatFirst(teamId, dbContext =>
            {
                HoldStoredWorkItems(dbContext, teamId, storedOfTheTeam);
                HoldStoredWorkItems(dbContext, otherTeamId, storedOfTheOtherTeam);

                for (var number = 1; number <= newOfTheTeam; number++)
                {
                    dbContext.WorkItems.Add(AWorkItemOf(teamId, $"NEW-{number}"));
                }
            });

        private async Task WhenTheTeamIsRefreshed(int teamId) => await RefreshInAScopeThatFirst(teamId, _ => { });

        private async Task RefreshInAScopeThatFirst(int teamId, Action<LighthouseAppContext> holds)
        {
            queuedRefresh = null;
            updater.TriggerUpdate(teamId);
            Assert.That(queuedRefresh, Is.Not.Null, "The Team updater queued no refresh for the Team, so there is nothing to observe.");

            using var scope = harness.NewScope();
            holds(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
            await queuedRefresh!(scope.ServiceProvider);
        }

        // --- Then ---

        private void ThenTheRefreshHistoryOfTheTeamCounts(int teamId, int expected, string why)
        {
            using var scope = harness.NewScope();
            var logged = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().RefreshLogs
                .AsNoTracking()
                .Where(log => log.EntityId == teamId && log.Type == RefreshType.Team)
                .Select(log => new { log.ItemCount, log.Success })
                .ToList();

            Assert.That(logged.Select(log => (log.ItemCount, log.Success)), Is.EqualTo(new[] { (expected, true) }),
                $"The Team's refresh history holds [{string.Join("; ", logged.Select(log => $"{log.ItemCount} items, success {log.Success}"))}], not one successful row counting {expected}: {why}. " +
                "Why it matters: the item count of a refresh is the number of the Team's Work Items the refresh holds, and an operator compares it across refreshes, so it must not turn into the stored count or leave out what the refresh holds. " +
                "How to fix: count the Team's Work Items held in the refresh's own scope when the row is written, whatever their state, and only those of this Team.");
        }

        // --- Fixture ---

        private static void HoldStoredWorkItems(LighthouseAppContext dbContext, int teamId, int count)
            => _ = dbContext.WorkItems.Where(item => item.TeamId == teamId).OrderBy(item => item.Id).Take(count).ToList();

        private static WorkItem AWorkItemOf(int teamId, string referenceId) => new()
        {
            ReferenceId = referenceId,
            Name = $"Story {referenceId}",
            Order = referenceId,
            Type = "User Story",
            State = "In Progress",
            StateCategory = StateCategories.Doing,
            CreatedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-5),
            StartedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-5),
            TeamId = teamId,
        };

        private static void RegisterTheTeamRefresh(IServiceCollection services)
        {
            services.AddWorkItems();

            services.AddScoped<ITeamDataService, ADataUpdateThatHoldsPartOfTheTeamsWorkItems>();
            services.AddScoped(_ => PortDoubles.PremiumLicence());
            services.AddScoped(_ => Mock.Of<IAppSettingService>(settings => settings.GetRefreshLogRetentionRuns() == 10));
            services.AddScoped(_ => Mock.Of<IWriteBackTriggerService>());
            services.AddScoped(_ => Mock.Of<IWriteBackCollector>());
            services.AddScoped(_ => Mock.Of<IConnectionHealthService>());
            services.AddScoped<TeamRepository>();
            services.AddScoped<PortfolioRepository>();
            services.AddScoped<Lighthouse.Backend.Modules.WorkItems.Contracts.IFeatureWorkReader, Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence.FeatureWorkReader>();
            services.AddScoped<Lighthouse.Backend.Modules.Refinement.Application.IRefinementSettingsStore, Lighthouse.Backend.Modules.Refinement.Adapters.Persistence.RefinementSettingsStore>();
            Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddScoped(services, _ => (Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery)new Lighthouse.Backend.Tests.TestDoubles.StructureNotBuilt());
            services.AddScoped<IUnitReader, UnitReader>();
        }

        /// <summary>
        /// Stands in for the tracker read: in the refresh's own scope it loads three of the Team's stored Work Items,
        /// adds a new one, removes one it loaded and saves, as a refresh that found one Work Item gone and one new does.
        /// </summary>
        private sealed class ADataUpdateThatHoldsPartOfTheTeamsWorkItems(LighthouseAppContext dbContext) : ITeamDataService
        {
            public async Task<SyncOutcome> UpdateTeamData(TeamOnItsConnection team)
            {
                var held = await dbContext.WorkItems.Where(item => item.TeamId == team.Team.Id).OrderBy(item => item.Id).Take(3).ToListAsync();
                dbContext.WorkItems.Add(AWorkItemOf(team.Team.Id, "NEW-1"));
                dbContext.WorkItems.Remove(held[0]);
                await dbContext.SaveChangesAsync();

                return SyncOutcome.DeltaSync(5, 1);
            }
        }
    }
}
