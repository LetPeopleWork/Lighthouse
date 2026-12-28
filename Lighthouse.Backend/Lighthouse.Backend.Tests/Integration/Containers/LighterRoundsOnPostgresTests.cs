using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.API.Integration.ResponsiveDuringUpdates;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// What a forecast round changes, and what it stages for the tracker, must not depend on the provider the instance
    /// lives on. The rounds run through the production queue against the one shared Postgres container, and what they
    /// stored is read back through a fresh context, ordered, because a provider may hand rows back in any order.
    /// </summary>
    [TestFixture]
    [Category("epic-6400-fast-with-many-features")]
    [Category("slice-05")]
    public class LighterRoundsOnPostgresTests : ForecastWhileItUpdatesAcceptanceTest
    {
        private const string TheFeature = "Billing Migration";

        private const string TheBystandingFeature = "Ledger Archive";

        private const string TheFeatureATeamWorksOn = "PAY-1";

        private const string TheFeatureNoTeamWorksOn = "PAY-2";

        private const string TheStartFieldInTheTracker = "Custom.Start85";

        private const string EveryTableWithAHashOfItsRows = """
            SELECT table_name || '=' || md5(query_to_xml(format('select * from %I as t order by t::text', table_name), false, false, '')::text) AS "Value"
            FROM information_schema.tables
            WHERE table_schema = 'public' AND table_type = 'BASE TABLE'
            ORDER BY table_name
            """;

        private static readonly string[] TablesARoundMayWrite = ["ForecastBase", "ForecastFingerprints", "IndividualSimulationResult", "RefreshLogs", "Portfolios"];

        private CapturedMaterialisations materialised = null!;

        private WebApplicationFactory<Program> hostOnSqlite = null!;

        protected override void ConfigureAdditionalServices(IServiceCollection services)
        {
            base.ConfigureAdditionalServices(services);

            materialised = new CapturedMaterialisations();
            CapturedMaterialisations.CountInto(services, materialised);
        }

        [SetUp]
        public async Task MoveTheInstanceToPostgres()
        {
            var connectionString = await SharedPostgresContainer.NewMigratedDatabaseAsync();

            hostOnSqlite = Factory;
            Factory = hostOnSqlite.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<LighthouseAppContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<LighthouseAppContext>>();
                services.AddDbContext<LighthouseAppContext>(options => options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                    npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres");
                }).AddInterceptors(NewItemsTakeTheirHolder.Instance));
                CapturedMaterialisations.CountInto(services, materialised);
            }));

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

            Draws.LetItCarryOn();
            await SharedHostTearDown.LeaveTheHostIdleOrFail(hostOnPostgres.Services);
        }

        [Test]
        public async Task A_computed_round_on_Postgres_changes_only_the_forecasts_of_the_Features_it_gathered()
        {
            var portfolio = GivenAPortfolioWithOneFeatureOfFiveItems(TheFeature);
            var bystander = GivenAPortfolioWithOneFeatureOfFiveItems(TheBystandingFeature);
            await GivenThePortfolioWasForecastBefore(bystander);
            await GivenThePortfolioWasForecastBefore(portfolio);
            GivenRunsThatFinish(inEveryTen: 8);

            var tablesBefore = await TheTablesAsTheyAre();
            var gatheredBefore = await TheForecastsOf(TheFeature);
            var bystanderBefore = await TheForecastsOf(TheBystandingFeature);
            await WhenTheRoundRunsFor(portfolio);
            var tablesAfter = await TheTablesAsTheyAre();

            var changed = tablesAfter.Where(table => tablesBefore[table.Key] != table.Value).Select(table => table.Key).ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await TheForecastsOf(TheFeature), Is.Not.EqualTo(gatheredBefore),
                    "The round replaced no forecast of the Feature it gathered, so it proves nothing about what else it left alone.");
                Assert.That(await TheForecastsOf(TheBystandingFeature), Is.EqualTo(bystanderBefore),
                    "The round changed the forecasts of a Feature of another Portfolio.");
                Assert.That(changed, Is.SubsetOf(TablesARoundMayWrite),
                    $"The round changed rows in tables that hold no forecast of its Features. Changed: {string.Join(", ", changed)}");
            }
        }

        [Test]
        public async Task A_computed_round_and_the_skipped_round_after_it_stage_the_same_values_on_Postgres_for_every_Feature_including_one_no_Team_works_on()
        {
            var portfolio = GivenAPortfolioWithOneFeatureOfFiveItems(TheFeature);
            GivenTheForecastIsWrittenBackToTheTracker(portfolio);
            GivenThePortfolioAlsoHoldsAFeatureNoTeamWorksOn(portfolio);
            GivenEveryFeaturesStartIsWrittenBackToo(portfolio);

            await WhenTheRoundRunsFor(portfolio);
            var staged = TheValuesTheTrackerReceived();
            var fromTheComputedRound = TheValuesByWorkItemAndField(staged);
            await WhenTheRoundRunsFor(portfolio);
            var fromTheSkippedRound = TheValuesByWorkItemAndField(TheValuesTheTrackerReceived().Skip(staged.Count));

            var feature = await TheFeatureAsTheClientSeesIt(TheFeature);
            var theStart85Day = TheStartPercentile(feature, 85).GetProperty("expectedDate").GetString()![..10];
            var theDayAuditTrailBegan = Now.UtcDateTime.AddDays(-3).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(fromTheComputedRound.GetValueOrDefault($"{TheFeatureATeamWorksOn} {TheStartFieldInTheTracker}"), Does.StartWith(theStart85Day),
                    "The Feature a Team works on was sent another start than its forecasted 85% start.");
                Assert.That(fromTheComputedRound.GetValueOrDefault($"{TheFeatureNoTeamWorksOn} {TheStartFieldInTheTracker}"), Does.StartWith(theDayAuditTrailBegan),
                    "The Feature no Team works on was sent another start than the day it began.");
                Assert.That(fromTheComputedRound, Does.ContainKey($"{TheFeatureNoTeamWorksOn} {TheStartFieldInTheTracker}"),
                    "The computed round staged nothing for the Feature no Team works on, so that Feature was never compared. Staged: "
                    + string.Join(", ", fromTheComputedRound.Keys));
                Assert.That(fromTheComputedRound, Does.ContainKey($"{TheFeatureATeamWorksOn} {TheForecastFieldInTheTracker}"),
                    "The computed round staged no forecast date for the Feature a Team works on, so there was no forecast to compare. Staged: "
                    + string.Join(", ", fromTheComputedRound.Keys));
                Assert.That(TheLastForecastRoundOf(portfolio)?.Skipped, Is.True, "The second round was to be the skipped one.");
                Assert.That(fromTheSkippedRound, Is.EquivalentTo(fromTheComputedRound),
                    "A skipped round stages what the computed round before it staged, Feature by Feature.");
            }
        }

        [Test]
        public async Task Without_a_write_back_mapping_neither_a_computed_nor_a_skipped_round_reads_a_forecast_histogram_on_Postgres()
        {
            var portfolio = GivenAPortfolioWithOneFeatureOfFiveItems(TheFeature);
            await GivenThePortfolioWasForecastBefore(portfolio);

            materialised.StartListening();
            await WhenTheRoundRunsFor(portfolio);
            materialised.StopListening();
            var readByTheComputedRound = materialised.Of<IndividualSimulationResult>();
            var computedAndRecorded = TheLastForecastRoundOf(portfolio)?.Skipped;

            materialised.StartListening();
            await WhenTheRoundRunsFor(portfolio);
            materialised.StopListening();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(computedAndRecorded, Is.False, "The first round was to compute.");
                Assert.That(TheLastForecastRoundOf(portfolio)?.Skipped, Is.True, "The second round was to be the skipped one.");
                Assert.That(readByTheComputedRound, Is.Zero, "The computed round read histograms it only replaced.");
                Assert.That(materialised.Of<IndividualSimulationResult>(), Is.Zero,
                    $"The skipped round read histograms it never uses. Read: {materialised.Describe()}");
            }
        }

        private Task WhenTheRoundRunsFor(SeededPortfolio portfolio)
            => RunUpdate(sp => sp.GetRequiredService<IForecastUpdater>().TriggerUpdate(portfolio.Id));

        private async Task<Dictionary<string, string>> TheTablesAsTheyAre()
        {
            using var scope = Factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var rows = await context.Database.SqlQueryRaw<string>(EveryTableWithAHashOfItsRows).ToListAsync();

            return rows.Select(row => row.Split('=', 2)).ToDictionary(parts => parts[0], parts => parts[1], StringComparer.Ordinal);
        }

        private async Task<string> TheForecastsOf(string featureName)
        {
            using var scope = Factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var featureId = await context.Features.AsNoTracking()
                .Where(candidate => candidate.Name == featureName)
                .Select(candidate => candidate.Id)
                .SingleAsync();
            var completion = await context.Set<WhenForecast>().AsNoTracking().Include(forecast => forecast.SimulationResults)
                .Where(forecast => forecast.FeatureId == featureId).ToListAsync();
            var starts = await context.Set<StartForecast>().AsNoTracking().Include(forecast => forecast.SimulationResults)
                .Where(forecast => forecast.FeatureId == featureId).ToListAsync();

            return string.Join("; ", completion.Cast<ForecastBase>().Concat(starts)
                .OrderBy(forecast => forecast.Id)
                .Select(forecast => $"{forecast.Id}@{forecast.CreationTime:O} {forecast.TotalTrials} runs [{string.Join(", ", forecast.SimulationResults.OrderBy(day => day.Key).Select(day => $"{day.Key}:{day.Value}"))}]"));
        }

        private RefreshLog? TheLastForecastRoundOf(SeededPortfolio portfolio)
        {
            using var scope = Factory.Services.CreateScope();
            return scope.ServiceProvider.GetRequiredService<IRefreshLogService>().GetRefreshLogs()
                .Where(log => log.Type == RefreshType.Forecast && log.EntityId == portfolio.Id)
                .MaxBy(log => log.Id);
        }

        private List<WriteBackFieldUpdate> TheValuesTheTrackerReceived()
            => ConnectorMock.Invocations
                .Where(call => call.Method.Name == nameof(IWriteBackTarget.WriteFieldsToWorkItems))
                .SelectMany(call => call.Arguments[1] as IReadOnlyList<WriteBackFieldUpdate> ?? [])
                .ToList();

        private static Dictionary<string, string> TheValuesByWorkItemAndField(IEnumerable<WriteBackFieldUpdate> updates)
            => updates.GroupBy(update => $"{update.WorkItemId} {update.TargetFieldReference}")
                .ToDictionary(group => group.Key, group => group.Last().Value);

        private void GivenThePortfolioAlsoHoldsAFeatureNoTeamWorksOn(SeededPortfolio portfolio)
        {
            using var scope = Factory.Services.CreateScope();
            var field = scope.ServiceProvider.GetRequiredService<IRepository<WorkTrackingSystemConnection>>()
                .GetById(portfolio.ConnectionId)!.AdditionalFieldDefinitions.Single(definition => definition.Reference == TheForecastFieldInTheTracker);
            var portfolios = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            var owner = portfolios.GetById(portfolio.Id)!;

            var auditTrail = new Feature
            {
                Name = "Audit Trail",
                ReferenceId = TheFeatureNoTeamWorksOn,
                Order = "20",
                Type = "Epic",
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                StartedDate = Now.UtcDateTime.AddDays(-3),
            };
            auditTrail.AdditionalFieldValues[field.Id] = string.Empty;
            Feature[] heldFeatures = [auditTrail];
            foreach (var held in heldFeatures)
            {
                held.IsHeldBy(owner);
            }
            scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features.AddRange(heldFeatures);

            portfolios.Update(owner);
            portfolios.Save().GetAwaiter().GetResult();
        }

        private void GivenEveryFeaturesStartIsWrittenBackToo(SeededPortfolio portfolio)
        {
            using var scope = Factory.Services.CreateScope();
            var connections = scope.ServiceProvider.GetRequiredService<IRepository<WorkTrackingSystemConnection>>();
            var connection = connections.GetById(portfolio.ConnectionId)!;

            var startField = new AdditionalFieldDefinition { Reference = TheStartFieldInTheTracker, DisplayName = "Start 85" };
            connection.AdditionalFieldDefinitions.Add(startField);
            connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
            {
                ValueSource = WriteBackValueSource.ForecastedStartPercentile85,
                AppliesTo = WriteBackAppliesTo.Portfolio,
                AdditionalFieldDefinition = startField,
                TargetValueType = WriteBackTargetValueType.Date,
            });
            connections.Update(connection);
            connections.Save().GetAwaiter().GetResult();

            var features = scope.ServiceProvider.GetRequiredService<IRepository<Feature>>();
            foreach (var feature in features.GetAll().Where(candidate => candidate.UpperUnits.Any(owner => owner.Id == portfolio.Id)).ToList())
            {
                feature.AdditionalFieldValues[startField.Id] = string.Empty;
                features.Update(feature);
            }

            features.Save().GetAwaiter().GetResult();
        }
    }
}
