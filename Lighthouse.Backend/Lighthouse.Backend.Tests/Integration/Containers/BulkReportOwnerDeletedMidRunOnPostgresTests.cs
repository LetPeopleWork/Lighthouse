using Lighthouse.Backend.Data;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.API.Integration.Reports;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// The owner deleted between being looked up and its report being saved, on PostgreSQL: the report's foreign key
    /// refuses the save there as it does on SQLite, and the bulk run must answer that owner alone and go on. A
    /// provider without foreign keys would save the orphan and prove nothing.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    [Category("epic-6350-bulk-reports")]
    public class BulkReportOwnerDeletedMidRunOnPostgresTests : BulkReportsAcceptanceTest
    {
        private WebApplicationFactory<Program> hostOnSqlite = null!;

        [SetUp]
        public async Task MoveTheInstanceToPostgres()
        {
            var connectionString = await SharedPostgresContainer.NewMigratedDatabaseAsync();

            Client.Dispose();
            hostOnSqlite = Factory;
            Factory = hostOnSqlite.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<LighthouseAppContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<LighthouseAppContext>>();
                services.AddDbContext<LighthouseAppContext>(options => options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                    npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres");
                }).AddInterceptors(ConnectionsOfUnitsAreStoredFirst.Instance));
            }));
            Client = Factory.CreateClient().AsSystemAdmin();

            using var scope = Factory.Services.CreateScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        // Runs before the base class's own tear-down, which then works on the SQLite host again, as its next set-up does.
        [TearDown]
        public async Task StopTheHostOnPostgres()
        {
            // Set-up failed before there was a host on Postgres.
            if (hostOnSqlite is null || ReferenceEquals(Factory, hostOnSqlite))
            {
                return;
            }

            await using var hostOnPostgres = Factory;
            Factory = hostOnSqlite;

            await SharedHostTearDown.LeaveTheHostIdleOrFail(hostOnPostgres.Services);
        }

        [Test]
        public async Task An_owner_deleted_between_lookup_and_save_fails_only_its_own_row_on_Postgres()
        {
            TheInstanceHasAPremiumLicence();
            var gravity = ATeam("Gravity");
            var zenith = ATeam("Zenith");
            TheCallerIsAdminOf(gravity, zenith);
            TheOwnerIsDeletedBetweenLookupAndSave(gravity);

            using var run = await CreateForEach(TheQuartersComparison, gravity, zenith);
            var outcomes = await TheOutcomesOf(run);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcomes.Select(outcome => (outcome.Status, outcome.Code)),
                    Is.EqualTo(new[] { (NotCreated, RunReason.NotSaved), (Created, (string?)null) }));
                Assert.That(StoredReports(), Is.EqualTo(1));
            }
        }
    }
}
