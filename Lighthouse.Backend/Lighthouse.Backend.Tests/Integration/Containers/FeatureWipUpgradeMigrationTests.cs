using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// The upgrade turns every stored Feature WIP into a whole number of at least 1 and switches the old auto-adjust
    /// off, in the Team's own columns and in its forecasting inputs alike: a Feature WIP of 0 reads 1, a Team that
    /// auto-adjusted keeps its last value, and every column the previous release reads is still there. Checked on
    /// both providers through the generated migrations, with the rows written as the previous release wrote them.
    /// </summary>
    [TestFixture]
    public class FeatureWipUpgradeMigrationTests : IntegrationFixture
    {
        private const string SqliteMigrationsBeforeTheUpgrade = "20261129130630_AddLeafCapacities";

        private const string PostgresMigrationsBeforeTheUpgrade = "20261129130640_AddLeafCapacities";

        private static readonly (int FeatureWip, bool AdjustsItself)[] WhatThePreviousReleaseStored = [(0, false), (1, false), (4, true)];

        private static readonly int[] TheFeatureWipsAfterTheUpgrade = [1, 1, 4];

        private static readonly bool[] NoTeamAdjustsItself = [false, false, false];

        // Started by the first Postgres case, so a run of the SQLite case alone needs no Docker.
        private SharedPostgresContainer? postgres;

        [OneTimeTearDown]
        public async Task StopPostgres()
        {
            if (postgres is not null)
            {
                await postgres.DisposeAsync();
            }
        }

        [Test]
        public async Task On_Sqlite_the_upgrade_makes_every_Feature_WIP_at_least_1_and_switches_the_auto_adjust_off()
        {
            var databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-featurewip-{Guid.NewGuid():N}.db");
            try
            {
                await using var provider = BuildSqliteProvider($"Data Source={databaseFile};Pooling=False");

                await GivenThePreviousReleaseStoredTheTeams(provider, SqliteMigrationsBeforeTheUpgrade);

                await WhenThisReleaseUpgradesTheDatabase(provider);

                await ThenEveryFeatureWipIsAtLeast1AndNoTeamAdjustsItself(provider);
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
        public async Task On_Postgres_the_upgrade_makes_every_Feature_WIP_at_least_1_and_switches_the_auto_adjust_off()
        {
            postgres ??= await SharedPostgresContainer.StartAsync();

            await using var provider = BuildPostgresProvider(postgres.ConnectionStringToANewDatabase());

            await GivenThePreviousReleaseStoredTheTeams(provider, PostgresMigrationsBeforeTheUpgrade);

            await WhenThisReleaseUpgradesTheDatabase(provider);

            await ThenEveryFeatureWipIsAtLeast1AndNoTeamAdjustsItself(provider);
        }

        private static async Task GivenThePreviousReleaseStoredTheTeams(ServiceProvider provider, string lastMigrationOfThePreviousRelease)
        {
            using var scope = provider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            await context.GetService<IMigrator>().MigrateAsync(lastMigrationOfThePreviousRelease);

            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();

            foreach (var (featureWip, adjustsItself) in WhatThePreviousReleaseStored)
            {
                var team = new Team
                {
                    Name = $"Team holding {featureWip}",
                    WorkTrackingSystemConnectionId = connection.Id,
                    DataRetrievalValue = "project = PAY",
                    WorkItemTypes = ["User Story"],
                    ToDoStates = ["To Do"],
                    DoingStates = ["In Progress"],
                    DoneStates = ["Done"],
                    ThroughputHistory = 30,
                };
                context.Teams.Add(team);
                await context.SaveChangesAsync();

                await context.Database.ExecuteSqlAsync($"""UPDATE "Teams" SET "FeatureWIP" = {featureWip}, "AutomaticallyAdjustFeatureWIP" = {adjustsItself} WHERE "Id" = {team.Id}""");
                await context.Database.ExecuteSqlAsync($"""
                    INSERT INTO "LeafCapacities" ("TeamId", "FeatureWip", "AutomaticallyAdjustFeatureWip", "UseFixedDatesForThroughput", "ThroughputHistoryDays")
                    VALUES ({team.Id}, {featureWip}, {adjustsItself}, {false}, {30})
                    """);
            }
        }

        private static async Task WhenThisReleaseUpgradesTheDatabase(ServiceProvider provider)
        {
            using var scope = provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.MigrateAsync();
        }

        private static async Task ThenEveryFeatureWipIsAtLeast1AndNoTeamAdjustsItself(ServiceProvider provider)
        {
            using var scope = provider.CreateScope();
            var database = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database;

            // Qualified with the table on purpose: SQLite reads an unknown double-quoted name on its own as a string,
            // so a dropped column would still seem to answer.
            var teamFeatureWips = await database.SqlQuery<int>($"""SELECT team."FeatureWIP" AS "Value" FROM "Teams" AS team ORDER BY team."Id" """).ToListAsync();
            var teamFlags = await database.SqlQuery<bool>($"""SELECT team."AutomaticallyAdjustFeatureWIP" AS "Value" FROM "Teams" AS team ORDER BY team."Id" """).ToListAsync();
            var capacityFeatureWips = await database.SqlQuery<int>($"""SELECT capacity."FeatureWip" AS "Value" FROM "LeafCapacities" AS capacity ORDER BY capacity."TeamId" """).ToListAsync();
            var capacityFlags = await database.SqlQuery<bool>($"""SELECT capacity."AutomaticallyAdjustFeatureWip" AS "Value" FROM "LeafCapacities" AS capacity ORDER BY capacity."TeamId" """).ToListAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teamFeatureWips, Is.EqualTo(TheFeatureWipsAfterTheUpgrade),
                    $"WHAT: the Teams' own Feature WIP reads [{string.Join(", ", teamFeatureWips)}] after the upgrade, expected [{string.Join(", ", TheFeatureWipsAfterTheUpgrade)}]. WHY: a Feature WIP is at least 1, a stored 0 already forecast as 1, and a Team that auto-adjusted keeps its last value. HOW: set every Feature WIP below 1 to 1 in Teams.");
                Assert.That(teamFlags, Is.EqualTo(NoTeamAdjustsItself),
                    $"WHAT: the Teams' auto-adjust reads [{string.Join(", ", teamFlags)}] after the upgrade. WHY: a rolled-back release must not resume adjusting the Feature WIP. HOW: set AutomaticallyAdjustFeatureWIP to false in Teams.");
                Assert.That(capacityFeatureWips, Is.EqualTo(TheFeatureWipsAfterTheUpgrade),
                    $"WHAT: the forecasting inputs' Feature WIP reads [{string.Join(", ", capacityFeatureWips)}] after the upgrade, expected [{string.Join(", ", TheFeatureWipsAfterTheUpgrade)}]. WHY: the forecast reads Feature WIP from the forecasting inputs, so they must hold the same values as the Teams. HOW: set every Feature WIP below 1 to 1 in LeafCapacities too.");
                Assert.That(capacityFlags, Is.EqualTo(NoTeamAdjustsItself),
                    $"WHAT: the forecasting inputs' auto-adjust reads [{string.Join(", ", capacityFlags)}] after the upgrade. WHY: no Team adjusts its Feature WIP any more. HOW: set AutomaticallyAdjustFeatureWip to false in LeafCapacities.");
            }
        }

        private static ServiceProvider BuildSqliteProvider(string connectionString)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICryptoService, FakeCryptoService>();
            services.AddDbContext<LighthouseAppContext>(options =>
                options.UseSqlite(connectionString, sqlite => sqlite.MigrationsAssembly("Lighthouse.Migrations.Sqlite")));

            return services.BuildServiceProvider();
        }

        private static ServiceProvider BuildPostgresProvider(string connectionString)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICryptoService, FakeCryptoService>();
            services.AddDbContext<LighthouseAppContext>(options =>
                options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres")));

            return services.BuildServiceProvider();
        }
    }
}
