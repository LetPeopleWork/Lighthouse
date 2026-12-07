using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Adapters.Persistence
{
    /// <summary>
    /// The forecast rows of an item are loaded only by a reader that asks Forecasting for them. Loading a Feature to
    /// refresh it, or a Portfolio by its id, hands back none of them, counted at the database's edge. Because the item
    /// no longer tracks its forecast, removing it saves even when a forecast round replaced its forecast meanwhile,
    /// and the database still removes the rows of a removed item. Runs on a relational database, which is what
    /// cascades a delete to rows nobody loaded.
    /// </summary>
    [TestFixture]
    public class ForecastRowsAreNotLoadedUnlessAskedRelationalTest
    {
        private static readonly DateTime WhenItWasSimulated = new(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc);

        private const string CheckoutReference = "CHECKOUT-1";

        private const int CheckoutForecastRows = 2;

        private const int SearchHistogramRows = 2;

        private readonly CapturedMaterialisations materialised = new();

        private ServicePortHarness harness = null!;

        private int checkoutId;

        private int portfolioId;

        private int teamId;

        [SetUp]
        public async Task GiveTheTestItsOwnDatabaseAndTwoForecastItems()
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddForecasting();
                services.AddSingleton(Mock.Of<IFeatureOrdering>());
                services.AddScoped<FeatureRepository>();
                services.AddScoped<PortfolioRepository>();
                CapturedMaterialisations.CountInto(services, materialised);
            });

            await SeedCheckoutAndSearchWithTheirForecasts();
        }

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public void Loading_a_Feature_to_refresh_it_reads_none_of_its_forecast_rows()
        {
            using var scope = harness.NewScope();
            var features = scope.ServiceProvider.GetRequiredService<FeatureRepository>();

            materialised.StartListening();
            var checkout = features.FeatureWithReferenceId(CheckoutReference);
            materialised.StopListening();

            Assert.That(checkout, Is.Not.Null, "the Feature to refresh was not found, so this check proves nothing");
            AssertNoForecastRowWasRead("Loading a Feature to refresh it");
        }

        [Test]
        public void Loading_a_Portfolio_by_its_id_reads_none_of_the_forecast_rows_of_its_Features()
        {
            using var scope = harness.NewScope();
            var portfolios = scope.ServiceProvider.GetRequiredService<PortfolioRepository>();

            materialised.StartListening();
            var portfolio = portfolios.GetById(portfolioId);
            materialised.StopListening();

            Assert.That(portfolio, Is.Not.Null, "the Portfolio was not found, so this check proves nothing");
            AssertNoForecastRowWasRead("Loading a Portfolio by its id");
        }

        [Test]
        public async Task Asking_Forecasting_for_the_forecast_of_a_Feature_reads_its_forecast_rows()
        {
            using var scope = harness.NewScope();
            var reader = scope.ServiceProvider.GetRequiredService<IItemForecastReader>();

            materialised.StartListening();
            await reader.ForecastsOf([checkoutId], ForecastParts.CompletionAndStarts);
            materialised.StopListening();

            Assert.That(
                materialised.Of<ForecastBase>(),
                Is.EqualTo(CheckoutForecastRows),
                $"Asking Forecasting for a Feature's forecast must read its completion and start rows once each. Read: {materialised.Describe()}");
        }

        [Test]
        public async Task Removing_a_Feature_whose_forecast_was_replaced_meanwhile_saves_and_leaves_none_of_its_forecast_rows()
        {
            using var refresh = harness.NewScope();
            var features = refresh.ServiceProvider.GetRequiredService<FeatureRepository>();
            var checkout = features.FeatureWithReferenceId(CheckoutReference)!;

            await ReplaceTheForecastOfCheckout();

            features.Remove(checkout);

            await Assert.DoesNotThrowAsync(
                features.Save,
                "Removing a Feature must not fail because a forecast round replaced its forecast rows meanwhile: the Feature does not hold them.");
            await AssertOnlySearchsForecastRowsRemain();
        }

        [Test]
        public async Task Removing_a_Feature_removes_its_forecast_and_histogram_rows()
        {
            using (var scope = harness.NewScope())
            {
                var features = scope.ServiceProvider.GetRequiredService<FeatureRepository>();
                features.Remove(features.FeatureWithReferenceId(CheckoutReference)!);
                await features.Save();
            }

            await AssertOnlySearchsForecastRowsRemain();
        }

        [TestCase(NoRows, NoRows)]
        [TestCase(FourRows, FourRows)]
        [TestCase(FourRows, TwoRows)]
        [TestCase(TwoRows, NoRows)]
        public async Task Replacing_a_forecast_through_the_store_stores_exactly_the_rows_of_the_last_replace(string first, string last)
        {
            await ReplaceTheForecastOfCheckoutWith(first);
            await ReplaceTheForecastOfCheckoutWith(last);

            Assert.That(
                await TheStoredRowsOfCheckout(),
                Is.EquivalentTo(TheRowsOf(last)),
                $"Replacing a forecast with {first} and then with {last} must store exactly the rows of {last}: none of the earlier rows kept, none of its rows or histograms lost.");
        }

        [Test]
        public async Task A_Feature_whose_forecast_was_replaced_by_no_rows_is_answered_as_having_no_forecast()
        {
            await ReplaceTheForecastOfCheckoutWith(NoRows);

            using var scope = harness.NewScope();
            var reader = scope.ServiceProvider.GetRequiredService<IItemForecastReader>();
            var checkout = (await reader.ForecastsOf([checkoutId], ForecastParts.CompletionAndStarts))[checkoutId];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(checkout.Completion().TotalTrials, Is.Zero, "A Feature with no completion rows has no completion forecast.");
                Assert.That(checkout.WhenWorkBegins().Source, Is.EqualTo(StartDateSource.Unknown), "A Feature with no start rows does not know when work begins.");
                Assert.That(checkout.LikelihoodFor(30), Is.Zero, "A Feature with no completion rows has a likelihood of 0 for any day.");
            }
        }

        private void AssertNoForecastRowWasRead(string load)
            => Assert.That(
                materialised.Of<ForecastBase>() + materialised.Of<IndividualSimulationResult>(),
                Is.Zero,
                $"{load} must read no forecast row: only a reader that asks Forecasting loads them. Read: {materialised.Describe()}");

        private async Task AssertOnlySearchsForecastRowsRemain()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var checkoutRows = await context.Set<WhenForecast>().CountAsync(row => row.FeatureId == checkoutId)
                + await context.Set<StartForecast>().CountAsync(row => row.FeatureId == checkoutId);
            var histogramRows = await context.Set<IndividualSimulationResult>().CountAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(checkoutRows, Is.Zero, "A removed Feature must leave none of its completion or start rows behind.");
                Assert.That(histogramRows, Is.EqualTo(SearchHistogramRows), "A removed Feature must leave none of its histogram rows behind, and the other Feature keeps all of its own.");
            }
        }

        private async Task SeedCheckoutAndSearchWithTheirForecasts()
        {
            int searchId;
            using (var scope = harness.NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

                var team = new Team { Name = "Atlas", WorkTrackingSystemConnection = AConnection("Atlas") };
                context.Teams.Add(team);
                await context.SaveChangesAsync();
                var portfolio = new Portfolio { Name = "Payments", WorkTrackingSystemConnection = AConnection("Payments") };
                var checkout = AnItem("Checkout", CheckoutReference, "1", team);
                var search = AnItem("Search", "SEARCH-1", "2", team);
                checkout.Portfolios.Add(portfolio);
                search.Portfolios.Add(portfolio);

                context.Features.AddRange(checkout, search);
                await context.SaveChangesAsync();

                (checkoutId, searchId, teamId, portfolioId) = (checkout.Id, search.Id, team.Id, portfolio.Id);
            }

            await ReplaceForecasts(new Dictionary<int, (WhenForecast Completion, StartForecast Start)>
            {
                [checkoutId] = (ACompletion(teamId, new() { [10] = 120, [14] = 80 }), AStart(new() { [2] = 150, [4] = 50 })),
                [searchId] = (ACompletion(teamId, new() { [7] = 100 }), AStart(new() { [1] = 100 })),
            });
        }

        private async Task ReplaceTheForecastOfCheckout()
            => await ReplaceForecasts(new Dictionary<int, (WhenForecast Completion, StartForecast Start)>
            {
                [checkoutId] = (ACompletion(null, new() { [9] = 100 }), AStart(new() { [3] = 100 })),
            });

        private const string NoRows = "no rows";

        private const string TwoRows = "one completion and one start row";

        private const string FourRows = "two completion and two start rows, one histogram empty";

        // A row is written as its kind, whether it belongs to the team, and its histogram, so a stored row and an
        // asked-for row compare by what they say rather than by their ids.
        private static readonly Dictionary<string, (bool OfTheTeam, Dictionary<int, int> Histogram)[][]> ReplacesByName = new()
        {
            [NoRows] = [[], []],
            [TwoRows] = [[(true, new() { [9] = 100 })], [(false, new() { [3] = 100 })]],
            [FourRows] =
            [
                [(true, new() { [10] = 120, [14] = 80 }), (false, new())],
                [(false, new() { [2] = 150, [4] = 50 }), (true, new() { [1] = 60, [3] = 30, [5] = 10 })],
            ],
        };

        private async Task ReplaceTheForecastOfCheckoutWith(string replace)
        {
            var (completions, starts) = (ReplacesByName[replace][0], ReplacesByName[replace][1]);

            using var scope = harness.NewScope();
            var store = scope.ServiceProvider.GetRequiredService<IItemForecastStore>();
            var stored = await store.ForecastsToReplace([checkoutId], CancellationToken.None);

            stored[checkoutId].ReplaceCompletion([.. completions.Select(row => ACompletion(row.OfTheTeam ? teamId : null, row.Histogram))]);
            stored[checkoutId].ReplaceStarts([.. starts.Select(row => new StartForecast(row.Histogram, WhenItWasSimulated) { TeamId = row.OfTheTeam ? teamId : null })]);

            await store.SaveReplaced(CancellationToken.None);
        }

        private static List<string> TheRowsOf(string replace)
            =>
            [
                .. ReplacesByName[replace][0].Select(row => RowSaying("completion", row.OfTheTeam, row.Histogram)),
                .. ReplacesByName[replace][1].Select(row => RowSaying("start", row.OfTheTeam, row.Histogram)),
            ];

        private async Task<List<string>> TheStoredRowsOfCheckout()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var completions = await context.Set<WhenForecast>().Include(row => row.SimulationResults).Where(row => row.FeatureId == checkoutId).ToListAsync();
            var starts = await context.Set<StartForecast>().Include(row => row.SimulationResults).Where(row => row.FeatureId == checkoutId).ToListAsync();

            return
            [
                .. completions.Select(row => RowSaying("completion", row.TeamId is not null, HistogramOf(row))),
                .. starts.Select(row => RowSaying("start", row.TeamId is not null, HistogramOf(row))),
            ];
        }

        private static Dictionary<int, int> HistogramOf(ForecastBase row)
            => row.SimulationResults.ToDictionary(result => result.Key, result => result.Value);

        private static string RowSaying(string kind, bool ofTheTeam, Dictionary<int, int> histogram)
            => $"{kind} of the {(ofTheTeam ? "team" : "item")}: {string.Join(", ", histogram.OrderBy(day => day.Key).Select(day => $"day {day.Key} x{day.Value}"))}";

        private async Task ReplaceForecasts(Dictionary<int, (WhenForecast Completion, StartForecast Start)> forecastsByItem)
        {
            using var scope = harness.NewScope();
            var store = scope.ServiceProvider.GetRequiredService<IItemForecastStore>();

            var stored = await store.ForecastsToReplace([.. forecastsByItem.Keys], CancellationToken.None);

            foreach (var (itemId, forecast) in forecastsByItem)
            {
                stored[itemId].ReplaceCompletion([forecast.Completion]);
                stored[itemId].ReplaceStarts([forecast.Start]);
            }

            await store.SaveReplaced(CancellationToken.None);
        }

        private static Feature AnItem(string name, string referenceId, string order, Team team)
            => new([(team, 1, 1)]) { Name = name, ReferenceId = referenceId, Order = order };

        private static WhenForecast ACompletion(int? teamId, Dictionary<int, int> histogram)
        {
            var row = new WhenForecast { TeamId = teamId, TotalTrials = 100, CreationTime = WhenItWasSimulated };
            row.SimulationResults.AddRange(histogram.Select(day => new IndividualSimulationResult { Key = day.Key, Value = day.Value }));

            return row;
        }

        private static StartForecast AStart(Dictionary<int, int> histogram)
            => new(histogram, WhenItWasSimulated);

        private static WorkTrackingSystemConnection AConnection(string owner)
            => new() { Name = $"{owner} Connection", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = "pat" };
    }
}
