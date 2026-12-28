using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// The column for the blocked rule set, on SQLite and on Postgres: the migrations make it, today's model writes it, and
    /// a rule set reads back as it was stored.
    /// </summary>
    [TestFixture]
    [Category("epic-5074-blocked-items")]
    public class BlockedRuleSetColumnTests : IntegrationFixture
    {
        [Test]
        public async Task Migration_OnSqlite_PersistsBlockedRuleSetJsonColumn()
        {
            var databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-blocked-5074-{Guid.NewGuid():N}.db");
            try
            {
                TestDatabaseTemplate.CopyTo(databaseFile);
                await using var provider = BuildSqliteProvider($"Data Source={databaseFile};Pooling=False");
                await AssertNoMigrationIsPendingAsync(provider);
                await AssertColumnPersistsAsync(provider);
            }
            finally
            {
                if (File.Exists(databaseFile))
                {
                    File.Delete(databaseFile);
                }
            }
        }

        [Test]
        public async Task Migration_OnPostgres_PersistsBlockedRuleSetJsonColumn()
        {
            await using var provider = BuildPostgresProvider(await SharedPostgresContainer.NewMigratedDatabaseAsync());
            await AssertNoMigrationIsPendingAsync(provider);
            await AssertColumnPersistsAsync(provider);
        }

        private static async Task AssertNoMigrationIsPendingAsync(ServiceProvider provider)
        {
            using var scope = provider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var pending = await context.Database.GetPendingMigrationsAsync();
            Assert.That(pending, Is.Empty, "every generated migration must apply cleanly on a real provider");
        }

        private static async Task AssertColumnPersistsAsync(ServiceProvider provider)
        {
            const string ruleSetJson = "{\"version\":1,\"mode\":\"or\",\"conditions\":[{\"fieldKey\":\"workitem.state\",\"operator\":\"equals\",\"value\":\"Blocked\"}]}";

            int teamWithRuleSetId;
            int teamWithoutRuleSetId;
            using (var writeScope = provider.CreateScope())
            {
                var context = writeScope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

                var teamWithRuleSet = NewTeam();
                teamWithRuleSet.BlockedRuleSetJson = ruleSetJson;
                var teamWithoutRuleSet = NewTeam();

                context.Teams.Add(teamWithRuleSet);
                context.Teams.Add(teamWithoutRuleSet);
                await context.SaveChangesAsync();

                teamWithRuleSetId = teamWithRuleSet.Id;
                teamWithoutRuleSetId = teamWithoutRuleSet.Id;
            }

            using var readScope = provider.CreateScope();
            var readContext = readScope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var reloadedWithRuleSet = await readContext.Teams.SingleAsync(t => t.Id == teamWithRuleSetId);
            var reloadedWithoutRuleSet = await readContext.Teams.SingleAsync(t => t.Id == teamWithoutRuleSetId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reloadedWithRuleSet.BlockedRuleSetJson, Is.EqualTo(ruleSetJson),
                    "the migrated BlockedRuleSetJson column must round-trip a stored rule set");
                Assert.That(reloadedWithoutRuleSet.BlockedRuleSetJson, Is.Null,
                    "the migrated column is nullable — an owner that never configured a rule set reads back null");
            }
        }

        private static Team NewTeam()
        {
            return new Team
            {
                Name = $"Team {Guid.NewGuid():N}",
                StoredOn = new WorkTrackingSystemConnection
                {
                    Name = $"Connection {Guid.NewGuid():N}",
                    WorkTrackingSystem = WorkTrackingSystems.Jira,
                },
                DoneItemsCutoffDays = 0,
            };
        }

        private static ServiceProvider BuildSqliteProvider(string connectionString)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICryptoService, FakeCryptoService>();
            services.AddDbContext<LighthouseAppContext>(options =>
                options.UseSqlite(connectionString, sqlite => sqlite.MigrationsAssembly("Lighthouse.Migrations.Sqlite")).AddInterceptors(ConnectionsOfUnitsAreStoredFirst.Instance));

            return services.BuildServiceProvider();
        }

        private static ServiceProvider BuildPostgresProvider(string connectionString)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICryptoService, FakeCryptoService>();
            services.AddDbContext<LighthouseAppContext>(options =>
                options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres")).AddInterceptors(ConnectionsOfUnitsAreStoredFirst.Instance));

            return services.BuildServiceProvider();
        }
    }
}
