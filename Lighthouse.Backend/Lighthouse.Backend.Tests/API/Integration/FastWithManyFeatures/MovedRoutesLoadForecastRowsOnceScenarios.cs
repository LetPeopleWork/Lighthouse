using System.Globalization;
using System.Net.Http.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WorkItemRules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.API.Integration.FastWithManyFeatures
{
    /// <summary>
    /// A route that shows the forecast of an item reads each forecast row of the items it shows once. The rows are
    /// counted at the store's edge, so the scenarios hold however the reads are written: a route that loads the rows
    /// with the item and then asks for them again counts every row twice.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    public class MovedRoutesLoadForecastRowsOnceScenarios : FastWithManyFeaturesAcceptanceTest
    {
        private const string TheSizeChartRange = "startDate=2026-08-01&endDate=2026-10-24";

        private static readonly Dictionary<int, int> ADoneFeatureCompletionHistogram = new() { [10] = 30, [20] = 40, [30] = 30 };

        private static readonly Dictionary<int, int> ADoneFeatureStartHistogram = new() { [2] = 60, [6] = 40 };

        private static string TheMetricsOfThePortfolio(int portfolioId) => $"/api/latest/portfolios/{portfolioId}/metrics";

        private static string TheMetricsOfTheTeam(int teamId) => $"/api/latest/teams/{teamId}/metrics";

        [Test]
        public async Task The_Deliveries_of_Northwind_Platform_read_the_completion_forecast_rows_of_their_Features_once()
        {
            var northwind = GivenTheNorthwindInstance();
            GivenADeliveryHolding(northwind.Platform, CheckoutRedesign, SearchRevamp);

            var answer = await TheAnswerCountingWhatTheDatabaseHandsBack($"/api/latest/deliveries/portfolio/{northwind.Platform}");

            Assert.That(answer.GetProperty("active").GetArrayLength(), Is.EqualTo(1), "The Delivery is shown.");
            ThenEachForecastRowWasReadOnce(2 * HistogramRowsOfACompletionForecast + HistogramRowsOfACompletionForecast, "the Deliveries of Northwind Platform");
        }

        [Test]
        public async Task Checking_a_rule_for_Northwind_Platforms_Deliveries_reads_the_forecast_rows_of_the_matching_Features_once()
        {
            var northwind = GivenTheNorthwindInstance();
            var rule = new ValidateDeliveryRulesRequest { Rules = [new WorkItemRuleCondition { FieldKey = "feature.name", Operator = RuleOperators.Contains, Value = "re" }] };

            Materialised.StartListening();
            using var response = await Client.PostAsJsonAsync(new Uri($"/api/latest/portfolios/{northwind.Platform}/delivery-rules/validate", UriKind.Relative), rule);
            Materialised.StopListening();

            Assert.That(response.IsSuccessStatusCode, Is.True, $"The rule matches Checkout redesign and Search revamp: {response.StatusCode}");
            ThenEachForecastRowWasReadOnce(RowsOfAnOpenFeature[CheckoutRedesignsName] + RowsOfAnOpenFeature["Search revamp"], "the Features the rule matches");
        }

        [Test]
        public async Task The_Features_Northwind_Platform_has_in_progress_read_their_forecast_rows_once()
        {
            var northwind = GivenTheNorthwindInstance();

            var answer = await TheAnswerCountingWhatTheDatabaseHandsBack($"{TheMetricsOfThePortfolio(northwind.Platform)}/wip?asOfDate={TheDay}");

            ThenEachForecastRowWasReadOnce(RowsOfTheFeaturesShown(answer), "the Features in progress in Northwind Platform");
        }

        [Test]
        public async Task The_size_chart_of_Northwind_Platform_reads_the_forecast_rows_of_the_Features_it_shows_once()
        {
            var northwind = GivenTheNorthwindInstance();
            GivenTheFinishedFeatureHasItsForecastRows(LegacyCleanup, northwind.Atlas);

            var answer = await TheAnswerCountingWhatTheDatabaseHandsBack($"{TheMetricsOfThePortfolio(northwind.Platform)}/allFeaturesForSizeChart?{TheSizeChartRange}");

            ThenEachForecastRowWasReadOnce(RowsOfTheFeaturesShown(answer), "the Features of Northwind Platform's size chart");
        }

        [Test]
        public async Task The_cycle_times_of_Northwind_Platforms_finished_Features_read_their_forecast_rows_once()
        {
            var northwind = GivenTheNorthwindInstance();
            GivenTheFinishedFeatureHasItsForecastRows(LegacyCleanup, northwind.Atlas);

            var answer = await TheAnswerCountingWhatTheDatabaseHandsBack($"{TheMetricsOfThePortfolio(northwind.Platform)}/cycleTimeData?{TheSizeChartRange}");

            ThenEachForecastRowWasReadOnce(RowsOfTheFeaturesShown(answer), "the finished Features of Northwind Platform");
        }

        [Test]
        public async Task The_Features_Atlas_has_in_progress_read_their_forecast_rows_once()
        {
            var northwind = GivenTheNorthwindInstance();

            var answer = await TheAnswerCountingWhatTheDatabaseHandsBack(TheFeaturesInProgressRoute(northwind.Atlas));

            ThenEachForecastRowWasReadOnce(RowsOfTheFeaturesShown(answer), "the Features Atlas has in progress");
        }

        [Test]
        public async Task The_size_chart_of_Atlas_reads_the_forecast_rows_of_the_Features_it_shows_once()
        {
            var northwind = GivenTheNorthwindInstance();
            GivenTheFinishedFeatureHasItsForecastRows(LegacyCleanup, northwind.Atlas);

            var answer = await TheAnswerCountingWhatTheDatabaseHandsBack($"{TheMetricsOfTheTeam(northwind.Atlas)}/allFeaturesForSizeChart?{TheSizeChartRange}");

            ThenEachForecastRowWasReadOnce(RowsOfTheFeaturesShown(answer), "the Features of Atlas's size chart");
        }

        private static readonly Dictionary<string, int> RowsOfAnOpenFeature = new()
        {
            [CheckoutRedesignsName] = (2 * (HistogramRowsOfACompletionForecast + HistogramRowsOfAStartForecast)) + HistogramRowsOfAStartForecast,
            ["Search revamp"] = HistogramRowsOfACompletionForecast + (2 * HistogramRowsOfAStartForecast),
            ["Payment provider switch"] = HistogramRowsOfACompletionForecast + (2 * HistogramRowsOfAStartForecast),
            ["Refunds"] = HistogramRowsOfACompletionForecast + (2 * HistogramRowsOfAStartForecast),
            ["Legacy cleanup"] = HistogramRowsOfACompletionForecast + (2 * HistogramRowsOfAStartForecast),
        };

        private static string TheDay => Now.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private void ThenEachForecastRowWasReadOnce(int rowsOfTheItemsShown, string whatIsShown)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rowsOfTheItemsShown, Is.GreaterThan(0), $"The scenario must show Features that have forecast rows: {whatIsShown}.");
                Assert.That(
                    Materialised.Of<IndividualSimulationResult>(),
                    Is.EqualTo(rowsOfTheItemsShown),
                    $"Showing {whatIsShown} must read each forecast row of those Features once, which is {rowsOfTheItemsShown} rows, and no row twice. Read: {Materialised.Describe()}");
            }
        }

        private static int RowsOfTheFeaturesShown(System.Text.Json.JsonElement features)
            => TheNamesIn(features).Sum(name => RowsOfAnOpenFeature.GetValueOrDefault(name));

        private void GivenADeliveryHolding(int portfolioId, params string[] featureReferenceIds)
        {
            using var scope = Factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var features = context.Features.Where(feature => featureReferenceIds.Contains(feature.ReferenceId)).ToList();

            var delivery = new Delivery("Q4 release", Now.UtcDateTime.AddDays(30), portfolioId);
            delivery.ReplaceFeatures(features);
            context.Deliveries.Add(delivery);
            context.SaveChanges();
        }

        /// <summary>A finished Feature keeps the forecast it had when it was still open: one completion row set and two start row sets.</summary>
        private void GivenTheFinishedFeatureHasItsForecastRows(string featureReferenceId, int teamId)
        {
            using var scope = Factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var featureId = TheFeatureIdOf(featureReferenceId);

            context.Set<WhenForecast>().Add(new WhenForecast(ADoneFeatureCompletionHistogram)
            {
                FeatureId = featureId,
                TeamId = teamId,
                NumberOfItems = ItemsLeftOnAnOpenFeature,
                HasSufficientData = true,
                CreationTime = Now.UtcDateTime,
            });
            context.Set<StartForecast>().Add(new StartForecast(ADoneFeatureStartHistogram, null, Now.UtcDateTime) { FeatureId = featureId, TeamId = teamId });
            context.Set<StartForecast>().Add(new StartForecast(ADoneFeatureStartHistogram, null, Now.UtcDateTime) { FeatureId = featureId });
            context.SaveChanges();
        }
    }
}
