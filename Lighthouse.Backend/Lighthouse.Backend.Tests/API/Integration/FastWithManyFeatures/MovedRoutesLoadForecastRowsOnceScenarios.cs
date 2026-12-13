using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.API.Integration.Reports;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.API.Integration.FastWithManyFeatures
{
    /// <summary>
    /// A route that shows the forecast of an item reads each forecast row of the items it shows once. The rows are
    /// counted as the database context materialises them, so the scenarios hold however the reads are written: a route
    /// that loads the rows with the item and then asks for them again counts every row twice. Each scenario does what
    /// its route does: the metrics read, then the forecast of the items it shows.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    public class MovedRoutesLoadForecastRowsOnceScenarios
    {
        private const int RowsOfOneOpenFeature = 7;

        private const int HistogramRowsOfACompletionForecast = 3;

        private static readonly DateTime Today = new(2026, 10, 2, 9, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime TheStartOfTheChartRange = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly Dictionary<int, int> ACompletionHistogram = new() { [10] = 30, [20] = 40, [30] = 30 };

        private static readonly Dictionary<int, int> AStartHistogram = new() { [2] = 60, [6] = 40 };

        private readonly CapturedMaterialisations materialised = new();

        private ServicePortHarness harness = null!;

        private int portfolioId;

        private int teamId;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            harness = new ServicePortHarness(services =>
            {
                foreach (var registration in ReportsAtThePortTest.WhatItRegisters)
                {
                    services.Add(registration);
                }

                services.AddForecasting();
                services.AddScoped<IDeliveryRepository, DeliveryRepository>();
                services.AddScoped<IFeatureWorkReader, FeatureWorkReader>();
                services.AddScoped<DeliveryContentsReader>();
                CapturedMaterialisations.CountInto(services, materialised);
            });

            GivenNorthwindPlatformWithTwoOpenFeaturesAndOneFinishedOne();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task The_Deliveries_of_Northwind_Platform_read_the_forecast_rows_of_their_Features_once()
        {
            GivenADeliveryHoldingTheTwoOpenFeatures();
            using var scope = harness.NewScope();
            var deliveries = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();

            materialised.StartListening();
            var shown = deliveries.GetByPortfolioAsync(portfolioId).ToList();
            await ReadTheContentsOf(scope, shown);
            materialised.StopListening();

            ThenEachForecastRowWasReadOnce(shown.Sum(delivery => delivery.FeatureIds.Count) * HistogramRowsOfACompletionForecast, "the Deliveries of Northwind Platform");
        }

        [Test]
        public async Task Archiving_a_Delivery_of_Northwind_Platform_reads_the_forecast_rows_of_its_Features_once()
        {
            var deliveryId = GivenADeliveryHoldingTheTwoOpenFeatures();
            using var scope = harness.NewScope();
            var deliveries = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();

            materialised.StartListening();
            var archived = deliveries.GetById(deliveryId)!;
            await ReadTheContentsOf(scope, [archived]);
            materialised.StopListening();

            ThenEachForecastRowWasReadOnce(archived.FeatureIds.Count * HistogramRowsOfACompletionForecast, "the Delivery of Northwind Platform being archived");
        }

        [Test]
        public async Task The_Features_Northwind_Platform_has_in_progress_read_their_forecast_rows_once()
        {
            using var scope = harness.NewScope();
            var portfolio = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetById(portfolioId)!;
            var metrics = scope.ServiceProvider.GetRequiredService<IPortfolioMetricsService>();

            materialised.StartListening();
            var shown = metrics.GetInProgressFeaturesForPortfolio(portfolio, Today).ToList();
            await AskTheForecastPortFor(scope, shown);
            materialised.StopListening();

            ThenEachForecastRowWasReadOnce(shown.Count * RowsOfOneOpenFeature, "the Features in progress in Northwind Platform");
        }

        [Test]
        public async Task The_size_chart_of_Northwind_Platform_reads_the_forecast_rows_of_the_Features_it_shows_once()
        {
            using var scope = harness.NewScope();
            var portfolio = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetById(portfolioId)!;
            var metrics = scope.ServiceProvider.GetRequiredService<IPortfolioMetricsService>();

            materialised.StartListening();
            var shown = metrics.GetAllFeaturesForSizeChart(portfolio, TheStartOfTheChartRange, Today).ToList();
            await AskTheForecastPortFor(scope, shown);
            materialised.StopListening();

            ThenEachForecastRowWasReadOnce(shown.Count * RowsOfOneOpenFeature, "the Features of Northwind Platform's size chart");
        }

        [Test]
        public async Task The_Features_Atlas_has_in_progress_read_their_forecast_rows_once()
        {
            using var scope = harness.NewScope();
            var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(teamId)!;
            var metrics = scope.ServiceProvider.GetRequiredService<ITeamMetricsService>();

            materialised.StartListening();
            var shown = metrics.GetCurrentFeaturesInProgressForTeam(team, Today).ToList();
            await AskTheForecastPortFor(scope, shown);
            materialised.StopListening();

            ThenEachForecastRowWasReadOnce(shown.Count * RowsOfOneOpenFeature, "the Features Atlas has in progress");
        }

        [Test]
        public async Task The_size_chart_of_Atlas_reads_the_forecast_rows_of_the_Features_it_shows_once()
        {
            using var scope = harness.NewScope();
            var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(teamId)!;
            var metrics = scope.ServiceProvider.GetRequiredService<ITeamMetricsService>();

            materialised.StartListening();
            var shown = metrics.GetAllFeaturesForSizeChart(team, TheStartOfTheChartRange, Today).ToList();
            await AskTheForecastPortFor(scope, shown);
            materialised.StopListening();

            ThenEachForecastRowWasReadOnce(shown.Count * RowsOfOneOpenFeature, "the Features of Atlas's size chart");
        }

        private static async Task AskTheForecastPortFor(IServiceScope scope, List<Feature> shown)
            => await scope.ServiceProvider.GetRequiredService<IItemForecastReader>().ForecastsOf([.. shown.Select(feature => feature.Id)], ForecastParts.CompletionAndStarts);

        private static async Task ReadTheContentsOf(IServiceScope scope, IReadOnlyCollection<Delivery> deliveries)
            => await scope.ServiceProvider.GetRequiredService<DeliveryContentsReader>().ContentsOf(deliveries);

        private void ThenEachForecastRowWasReadOnce(int rowsOfTheItemsShown, string whatIsShown)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rowsOfTheItemsShown, Is.GreaterThan(0), $"The scenario must show Features that have forecast rows: {whatIsShown}.");
                Assert.That(
                    materialised.Of<IndividualSimulationResult>(),
                    Is.EqualTo(rowsOfTheItemsShown),
                    $"Showing {whatIsShown} must read each forecast row of those Features once, which is {rowsOfTheItemsShown} rows, and no row twice. Read: {materialised.Describe()}");
            }
        }

        private void GivenNorthwindPlatformWithTwoOpenFeaturesAndOneFinishedOne()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Northwind tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            context.WorkTrackingSystemConnections.Add(connection);

            var atlas = new Team
            {
                Name = "Atlas",
                StoredOn = connection,
                DataRetrievalValue = "project = NORTHWIND",
                WorkItemTypes = ["Story"],
                ToDoStates = ["New"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
                UpdateTime = Today,
            };
            var platform = new Portfolio
            {
                Name = "Northwind Platform",
                StoredOn = connection,
                DataRetrievalValue = "project = NORTHWIND AND type = Epic",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["New"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                UpdateTime = Today,
            };
            context.Teams.Add(atlas);
            context.Portfolios.Add(platform);
            context.SaveChanges();

            var features = new[]
            {
                AFeature("NW-1", "Checkout redesign", "0001", atlas, finished: false),
                AFeature("NW-2", "Search revamp", "0002", atlas, finished: false),
                AFeature("NW-3", "Legacy cleanup", "0003", atlas, finished: true),
            };
            foreach (var feature in features)
            {
                feature.IsHeldBy(platform);
                context.Features.AddRange(feature);
            }

            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);

            foreach (var feature in features)
            {
                GivenForecastRowsFor(context, feature.Id, atlas.Id);
                context.WorkItems.Add(new WorkItem(AStoryOf(feature), atlas));
            }

            context.SaveChanges();
            (portfolioId, teamId) = (platform.Id, atlas.Id);
        }

        private static Feature AFeature(string referenceId, string name, string order, Team team, bool finished)
        {
            var feature = new Feature(new WorkItemBase
            {
                ReferenceId = referenceId,
                Name = name,
                Type = "Epic",
                State = finished ? "Done" : "In Progress",
                StateCategory = finished ? StateCategories.Done : StateCategories.Doing,
                Order = order,
                CreatedDate = Today.AddDays(-40),
                StartedDate = Today.AddDays(-20),
                ClosedDate = finished ? Today.AddDays(-2) : null,
            }, []);
            feature.AddOrUpdateWorkForTeam(team, finished ? 0 : 5, 8);

            return feature;
        }

        private static WorkItemBase AStoryOf(Feature feature)
            => new()
            {
                ReferenceId = $"{feature.ReferenceId}-story",
                Name = $"Work on {feature.ReferenceId}",
                Type = "Story",
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                ParentReferenceId = feature.ReferenceId,
                StartedDate = Today.AddDays(-3),
                CreatedDate = Today.AddDays(-5),
                Order = "1",
            };

        /// <summary>One completion forecast of the Team and two start forecasts, one of the Team and one across the Teams: seven histogram rows.</summary>
        private static void GivenForecastRowsFor(LighthouseAppContext context, int featureId, int forTeamId)
        {
            context.Set<WhenForecast>().Add(new WhenForecast(ACompletionHistogram) { FeatureId = featureId, TeamId = forTeamId, NumberOfItems = 5, HasSufficientData = true, CreationTime = Today });
            context.Set<StartForecast>().Add(new StartForecast(AStartHistogram, null, Today) { FeatureId = featureId, TeamId = forTeamId });
            context.Set<StartForecast>().Add(new StartForecast(AStartHistogram, null, Today) { FeatureId = featureId });
        }

        private int GivenADeliveryHoldingTheTwoOpenFeatures()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var featureIds = context.Features.Where(feature => feature.ReferenceId == "NW-1" || feature.ReferenceId == "NW-2").Select(feature => feature.Id).ToList();

            var delivery = new Delivery("Q4 release", Today.AddDays(30), portfolioId);
            delivery.ReplaceFeatures(featureIds);
            context.Deliveries.Add(delivery);
            context.SaveChanges();

            return delivery.Id;
        }
    }
}
