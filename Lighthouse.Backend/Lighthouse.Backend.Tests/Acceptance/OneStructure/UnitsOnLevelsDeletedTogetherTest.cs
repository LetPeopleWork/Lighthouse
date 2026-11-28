using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.Integration.Containers;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

// Deletions that race each other run on Postgres, in a container, where two transactions really overlap. The test
// tier guard knows a container fixture by this namespace, so the fast loop leaves it out.
namespace Lighthouse.Backend.Tests.Integration.Containers.Acceptance.OneStructure
{
    /// <summary>
    /// A deleted unit never leaves an API key without a unit, because such a key would read with its owner's full
    /// access: not when a Team and a Portfolio that share a key are deleted at the same moment, and not when a key for
    /// a Team is saved while that Team is being deleted. One migrated database serves the class; each scenario creates
    /// units and keys of its own in it. The overlap of the two transactions is not forced,
    /// so a single green run is not proof that a race can never leave a key without a unit.
    /// </summary>
    [TestFixture]
    public class UnitsOnLevelsDeletedTogetherTest : IntegrationFixture
    {
        private SharedPostgresContainer postgres = null!;

        private ServiceProvider services = null!;

        private QueueThatRunsAtOnce queue = null!;

        private int connectionId;

        [OneTimeSetUp]
        public async Task MigrateOnePostgresDatabase()
        {
            postgres = await SharedPostgresContainer.StartAsync();
            var connectionString = await postgres.ConnectionStringToANewCreatedDatabaseAsync();
            queue = new QueueThatRunsAtOnce();

            var collection = new ServiceCollection();
            collection.AddLogging();
            collection.AddSingleton<ICryptoService, FakeCryptoService>();
            collection.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow));
            collection.AddDbContext<LighthouseAppContext>(options => options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres")));
            UnitServicesAsTheProductBuildsThem.Register(collection, StartUpDomainEventHandlers.RegistrationsOf(typeof(UnitDeleted)), queue, new UnitEventsSeen(), new ForecastsAskedFor());
            services = collection.BuildServiceProvider();
            queue.RunIn(services.CreateScope);

            using var scope = services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            await dbContext.Database.MigrateAsync();
            var jira = new WorkTrackingSystemConnection { Name = "letpeoplework.atlassian.net", WorkTrackingSystem = WorkTrackingSystems.Jira };
            dbContext.WorkTrackingSystemConnections.Add(jira);
            await dbContext.SaveChangesAsync();
            connectionId = jira.Id;
        }

        [OneTimeTearDown]
        public async Task StopPostgres()
        {
            await services.DisposeAsync();
            await postgres.DisposeAsync();
        }

        [Test]
        public async Task A_Team_and_a_Portfolio_sharing_one_key_deleted_at_the_same_time_leave_the_key_deleted()
        {
            var team = await GivenATeam("Payments");
            var portfolio = await GivenAPortfolio("Checkout");
            var shared = await GivenAKeyLimitedTo(team, portfolio);

            await WhenTheseUnitsAreDeletedAtTheSameTime(team, portfolio);

            ThenTheKeyIsDeleted(shared, $"limited to {team} and {portfolio}, both deleted at once");
        }

        [Test]
        public async Task A_key_saved_for_a_Team_while_the_Team_is_deleted_ends_deleted_or_still_limited_to_that_Team()
        {
            var team = await GivenATeam("Platform");
            var earlier = await GivenAKeyLimitedTo(team);

            var late = await WhenAKeyIsSavedForTheTeamWhileItIsDeleted(team);

            ThenNoKeyIsLeftWithoutAUnit(team, earlier, late);
        }

        private async Task<UnitId> GivenATeam(string name)
        {
            using var scope = services.CreateScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateTeam(new Team
            {
                Name = $"{name} {Guid.NewGuid():N}",
                WorkTrackingSystemConnectionId = connectionId,
                DataRetrievalValue = $"project = {name.ToUpperInvariant()}",
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            }, CancellationToken.None);
            return ((UnitSaveOutcome.UnitSaved)outcome).Unit;
        }

        private async Task<UnitId> GivenAPortfolio(string name)
        {
            using var scope = services.CreateScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreatePortfolio(new Portfolio
            {
                Name = $"{name} {Guid.NewGuid():N}",
                WorkTrackingSystemConnectionId = connectionId,
                DataRetrievalValue = $"project = {name.ToUpperInvariant()}",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            }, CancellationToken.None);
            return ((UnitSaveOutcome.UnitSaved)outcome).Unit;
        }

        private async Task<int> GivenAKeyLimitedTo(params UnitId[] units)
        {
            using var scope = services.CreateScope();
            return await UnitKeyedRows.AKeyLimitedTo(scope.ServiceProvider, units);
        }

        private async Task WhenTheseUnitsAreDeletedAtTheSameTime(params UnitId[] units)
            => await Task.WhenAll(units.Select(unit => Task.Run(() => Delete(unit))));

        /// <summary>The key's id, or null when the save was refused because the Team was already gone, which is safe.</summary>
        private async Task<int?> WhenAKeyIsSavedForTheTeamWhileItIsDeleted(UnitId team)
        {
            var deletion = Task.Run(() => Delete(team));
            var saving = Task.Run(() => SaveAKeyOrHearItRefused(team));
            await Task.WhenAll(deletion, saving);
            return await saving;
        }

        private async Task<int?> SaveAKeyOrHearItRefused(UnitId team)
        {
            try
            {
                return await GivenAKeyLimitedTo(team);
            }
#pragma warning disable CA1031 // a save refused for any reason leaves no key at all, which is one of the safe ends this scenario allows
            catch (Exception)
#pragma warning restore CA1031
            {
                return null;
            }
        }

        private async Task Delete(UnitId unit)
        {
            using var scope = services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().Delete(unit, CancellationToken.None);
        }

        private void ThenTheKeyIsDeleted(int keyId, string what)
        {
            var state = KeyState(keyId);

            Assert.That(state, Is.Null,
                $"The key {what} is still there: {state}. A key whose units are all deleted is deleted with the last of them, however the deletions overlap; left with no unit it would read with its owner's full access.");
        }

        private void ThenNoKeyIsLeftWithoutAUnit(UnitId team, int earlierKey, int? lateKey)
        {
            var earlier = KeyState(earlierKey);
            var late = lateKey is { } saved ? KeyState(saved) : null;
            var lateStillLimitedToTheTeam = $"key for {team.Level} {team.Number} limited to [{team.Level} {team.Number}]";

            using (Assert.EnterMultipleScope())
            {
                Assert.That(earlier, Is.Null,
                    $"The key that was limited to {team} before the deletion is still there: {earlier}. Its only unit was deleted, so the key is deleted with it.");
                Assert.That(late, Is.Null.Or.EqualTo(lateStillLimitedToTheTeam),
                    $"The key saved for {team} while it was being deleted ended as: {late}. Its save may be refused, it may be deleted with the Team, or it may keep its row on the deleted Team, which grants nothing; it may never be left with no unit, which reads as its owner's full access.");
            }
        }

        private string? KeyState(int keyId)
        {
            using var scope = services.CreateScope();
            return UnitKeyedRows.KeyState(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>(), keyId);
        }
    }
}
