using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Adapters.Persistence
{
    /// <summary>
    /// Reading the forecast of an item hands back each histogram row of the asked parts once, counted at the database's
    /// edge, so a reader that loads a row twice or loads a row the parts do not name is caught whichever way it is written.
    /// </summary>
    [TestFixture]
    public class ItemForecastStoreMaterialisationTest
    {
        private static readonly DateTime WhenItWasSimulated = new(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc);

        private const int CompletionHistogramRows = 3;

        private const int ItemStartHistogramRows = 4;

        private const int TeamStartHistogramRows = 2;

        private readonly CapturedMaterialisations materialised = new();

        private ServicePortHarness harness = null!;

        private int checkoutId;

        private int searchId;

        [SetUp]
        public async Task GiveTheTestItsOwnDatabaseAndSomeForecasts()
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddForecasting();
                CapturedMaterialisations.CountInto(services, materialised);
            });

            await SeedTwoItems();
        }

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [TestCase(ForecastParts.CompletionAndStarts, CompletionHistogramRows + ItemStartHistogramRows + TeamStartHistogramRows)]
        [TestCase(ForecastParts.CompletionAndItemStart, CompletionHistogramRows + ItemStartHistogramRows)]
        [TestCase(ForecastParts.Completion, CompletionHistogramRows)]
        [TestCase(ForecastParts.CompletionAndStartsWithoutHistograms, 0)]
        [TestCase(ForecastParts.CompletionWithoutHistograms, 0)]
        public async Task Hand_back_each_histogram_row_of_the_asked_parts_once_and_no_other(ForecastParts parts, int histogramRowsOfTheseParts)
        {
            using var scope = harness.NewScope();
            var reader = scope.ServiceProvider.GetRequiredService<IItemForecastReader>();

            materialised.StartListening();
            await reader.ForecastsOf([checkoutId, searchId], parts);
            materialised.StopListening();

            Assert.That(
                materialised.Of<IndividualSimulationResult>(),
                Is.EqualTo(histogramRowsOfTheseParts),
                $"Reading {parts} must hand back the histogram rows it names once each. Read: {materialised.Describe()}");
        }

        private async Task SeedTwoItems()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var team = new Team { Name = "Atlas", WorkTrackingSystemConnection = AConnection("Atlas") };
            context.Teams.Add(team);
            await context.SaveChangesAsync();
            var portfolio = new Portfolio { Name = "Payments", WorkTrackingSystemConnection = AConnection("Payments") };

            var checkout = AnItem("Checkout", "CHECKOUT-1", "1", team);
            var search = AnItem("Search", "SEARCH-1", "2", team);

            checkout.Portfolios.Add(portfolio);
            search.Portfolios.Add(portfolio);

            context.Features.AddRange(checkout, search);
            await context.SaveChangesAsync();

            // The rows name their item and team by id, so they are stored once both have one.
            context.Set<WhenForecast>().AddRange(ACompletion(checkout, team, new() { [10] = 120, [14] = 80 }), ACompletion(search, team, new() { [7] = 100 }));
            context.Set<StartForecast>().AddRange(
                AStart(checkout, null, new() { [2] = 150, [4] = 50 }),
                AStart(checkout, team, new() { [1] = 100, [3] = 100 }),
                AStart(search, null, new() { [1] = 60, [5] = 40 }));
            await context.SaveChangesAsync();

            (checkoutId, searchId) = (checkout.Id, search.Id);
        }

        private static Feature AnItem(string name, string referenceId, string order, Team team)
            => new([(team, 1, 1)]) { Name = name, ReferenceId = referenceId, Order = order };

        private static WhenForecast ACompletion(Feature item, Team team, Dictionary<int, int> histogram)
        {
            var row = new WhenForecast { FeatureId = item.Id, TeamId = team.Id, TotalTrials = 100, CreationTime = WhenItWasSimulated };
            row.SimulationResults.AddRange(histogram.Select(day => new IndividualSimulationResult { Key = day.Key, Value = day.Value }));

            return row;
        }

        private static StartForecast AStart(Feature item, Team? team, Dictionary<int, int> histogram)
            => new(histogram, team, 100, WhenItWasSimulated) { FeatureId = item.Id };

        private static WorkTrackingSystemConnection AConnection(string owner)
            => new() { Name = $"{owner} Connection", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = "pat" };
    }
}
