using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// Two people create a unit at the same moment, one on each level, in an installation that has a connection and no
    /// unit yet. The same steps run on either database; the database is a migrated copy that belongs to the scenario.
    /// </summary>
    internal sealed class TwoUnitsCreatedAtOnce : IAsyncDisposable
    {
        private static readonly string[] LeafItemTypes = ["User Story", "Bug"];

        private static readonly string[] UpperItemTypes = ["Epic"];

        private readonly ServiceProvider services;

        private TwoUnitsCreatedAtOnce(Action<DbContextOptionsBuilder> useTheDatabase) => services = Compose(useTheDatabase);

        public static TwoUnitsCreatedAtOnce OnSqlite(string databaseFile)
            => new(options => options.UseSqlite($"Data Source={databaseFile};Pooling=False", DatabaseConfigurator.ConfigureSqlite));

        public static TwoUnitsCreatedAtOnce OnPostgres(string connectionString)
            => new(options => options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres")));

        public ValueTask DisposeAsync() => services.DisposeAsync();

        public async Task GivenAConnectionThatFillsBothLevelsAndNoUnit()
        {
            var schema = new StoredSchema(services);
            await schema.Insert("WorkTrackingSystemConnections", new() { ["Id"] = 1, ["Name"] = "Jira Cloud", ["WorkTrackingSystem"] = (int)WorkTrackingSystems.Jira, ["AuthenticationMethodKey"] = "jira.cloud", ["ConcurrencyToken"] = Guid.NewGuid() });
            await schema.Insert("ConnectionMappings", new() { ["ConnectionId"] = 1 });
            await schema.Insert("ConnectionLevelMappings", new() { ["ConnectionId"] = 1, ["LevelKey"] = 1, ["ItemTypes"] = LeafItemTypes, ["Origin"] = "FilledFromUnits", ["ConcurrencyToken"] = Guid.NewGuid() });
            await schema.Insert("ConnectionLevelMappings", new() { ["ConnectionId"] = 1, ["LevelKey"] = 2, ["ItemTypes"] = UpperItemTypes, ["Origin"] = "FilledFromUnits", ["ConcurrencyToken"] = Guid.NewGuid() });
        }

        public async Task<(int Leaf, int Upper)> WhenTwoPeopleCreateAUnitOnEachLevelAtOnce()
        {
            using var firstWriter = services.CreateScope();
            using var secondWriter = services.CreateScope();
            var leaf = new Team
            {
                Name = "Search",
                WorkTrackingSystemConnectionId = 1,
                DataRetrievalValue = "project = SEARCH",
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            var upper = new Portfolio
            {
                Name = "Checkout Revamp",
                WorkTrackingSystemConnectionId = 1,
                DataRetrievalValue = "project = REVAMP",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };

            var outcomes = await Task.WhenAll(
                Task.Run(() => firstWriter.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateTeam(leaf, CancellationToken.None)),
                Task.Run(() => secondWriter.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreatePortfolio(upper, CancellationToken.None)));

            Assert.That(outcomes, Has.All.InstanceOf<UnitSaveOutcome.UnitSaved>(),
                $"WHAT: creating two units at once answered [{string.Join(", ", outcomes.Select(outcome => outcome.ToString()))}], expected both saved. WHY: two people adding units at the same time must both succeed. HOW: take each number from the counter inside the insert's own transaction, so the second writer waits rather than fails.");

            return (leaf.Id, upper.Id);
        }

        public static void ThenTheyTookTwoDifferentNumbers((int Leaf, int Upper) created)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(created.Leaf, Is.Not.EqualTo(created.Upper),
                    $"WHAT: the two new units both got number {created.Leaf}. WHY: a number names one unit on any level, since many places still pass a unit as a bare number. HOW: take every new number from the one counter for all levels, in one update that returns it.");
                Assert.That(new[] { created.Leaf, created.Upper }, Has.All.GreaterThan(0),
                    $"WHAT: the new units got the numbers {created.Leaf} and {created.Upper}, expected both above 0. WHY: 0 stands for a unit that is not stored. HOW: give the stored number back to the unit that was created.");
            }
        }

        private static ServiceProvider Compose(Action<DbContextOptionsBuilder> useTheDatabase)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICryptoService, FakeCryptoService>();
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow));
            services.AddDbContext<LighthouseAppContext>(useTheDatabase);
            var queue = new QueueThatRunsAtOnce();
            UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());

            var provider = services.BuildServiceProvider();
            queue.RunIn(provider.CreateScope);
            return provider;
        }
    }
}
