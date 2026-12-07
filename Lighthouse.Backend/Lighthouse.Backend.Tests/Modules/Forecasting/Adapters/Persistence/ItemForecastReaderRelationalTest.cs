using System.Data.Common;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Adapters.Persistence
{
    /// <summary>
    /// The forecast of an item is asked for by the item's id and the parts the reader needs, and it answers with the
    /// rows the read it replaces gave, on a real relational database: completion rows, start rows and the histograms
    /// of both, never more and never fewer for the parts asked, and an item with nothing stored still gets an answer.
    /// </summary>
    [TestFixture]
    public class ItemForecastReaderRelationalTest
    {
        private const string ReaderPort = "Lighthouse.Backend.Modules.Forecasting.Contracts.IItemForecastReader";

        private const string PartsChoice = "Lighthouse.Backend.Modules.Forecasting.Contracts.ForecastParts";

        private const string CompletionAndStarts = "CompletionAndStarts";

        private const string CompletionAndItemStart = "CompletionAndItemStart";

        private const string Completion = "Completion";

        private const string CompletionAndStartsWithoutHistograms = "CompletionAndStartsWithoutHistograms";

        private const string CompletionWithoutHistograms = "CompletionWithoutHistograms";

        private const string EveryFeatureById = "every feature by id";

        private const string TheFeaturesOfThePortfolioForTheList = "the features of the portfolio for the list";

        private const string TheFeaturesOfThePortfolio = "the features of the portfolio";

        private const string TheFeaturesOfTheDelivery = "the features of the delivery";

        private const string TheFeaturesTheTeamsWorkOn = "the features the teams work on";

        private const string TheWholeGraphWithoutHistograms = "the whole graph without histograms";

        private static readonly DateTime WhenItWasSimulated = new(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc);

        private ServicePortHarness harness = null!;

        private SelectCounter selects = null!;

        private Team atlas = null!;

        private Team borealis = null!;

        private int checkoutId;

        private int searchId;

        private int planningId;

        private int emptyId;

        private int portfolioId;

        private int deliveryId;

        private readonly Dictionary<int, (List<WhenForecast> Completion, List<StartForecast> Starts)> seeded = [];

        private static IEnumerable<TestCaseData> EveryChoiceAgainstTheReadItReplaces()
        {
            yield return new TestCaseData(CompletionAndStarts, EveryFeatureById).SetName("Completion and starts give what the read of every feature by id gave");
            yield return new TestCaseData(CompletionAndItemStart, TheFeaturesOfThePortfolioForTheList).SetName("Completion and the item start give what the list read of a portfolio's features gave");
            yield return new TestCaseData(Completion, TheFeaturesOfThePortfolio).SetName("Completion gives what a portfolio's features carried");
            yield return new TestCaseData(Completion, TheFeaturesOfTheDelivery).SetName("Completion gives what a delivery's features carried");
            yield return new TestCaseData(CompletionAndStartsWithoutHistograms, TheFeaturesTheTeamsWorkOn).SetName("Completion and starts without histograms give what the read of the teams' features gave");
            yield return new TestCaseData(CompletionWithoutHistograms, TheWholeGraphWithoutHistograms).SetName("Completion without histograms gives what the whole graph read gave");
        }

        private static IEnumerable<TestCaseData> EveryChoiceAndWhatItMustLoad()
        {
            yield return new TestCaseData(CompletionAndStarts, true, true, true).SetName("Completion and starts load the item start, every team start and the histograms");
            yield return new TestCaseData(CompletionAndItemStart, true, false, true).SetName("Completion and the item start load only the item's own start row, with histograms");
            yield return new TestCaseData(Completion, false, false, true).SetName("Completion loads no start row, so the start stays unknown");
            yield return new TestCaseData(CompletionAndStartsWithoutHistograms, true, true, false).SetName("Completion and starts without histograms load the start rows but no histogram");
            yield return new TestCaseData(CompletionWithoutHistograms, false, false, false).SetName("Completion without histograms loads neither start rows nor histograms");
        }

        private static IEnumerable<TestCaseData> EveryChoice()
        {
            foreach (var choice in new[] { CompletionAndStarts, CompletionAndItemStart, Completion, CompletionAndStartsWithoutHistograms, CompletionWithoutHistograms })
            {
                yield return new TestCaseData(choice);
            }
        }

        [SetUp]
        public async Task GiveTheTestItsOwnDatabaseAndSomeForecasts()
        {
            selects = new SelectCounter();
            harness = new ServicePortHarness(services =>
            {
                services.AddForecasting();
                services.ConfigureDbContext<LighthouseAppContext>((_, options) => options.AddInterceptors(selects));
            });

            await SeedFourItemsInOnePortfolio();
        }

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [TestCaseSource(nameof(EveryChoiceAgainstTheReadItReplaces))]
        public void Give_each_item_the_rows_the_read_it_replaces_gave(string parts, string oldRead)
        {
            var theRead = TheReadItReplaces(oldRead);

            Assert.That(theRead, Is.Not.Empty, $"{oldRead} returned no item, so any reader would pass the comparison. The seeded items must be reachable through every old read; fix the seeding so the comparison has rows to compare.");

            var answers = TheForecastsOf(AllFourItems(), parts);

            Assert.That(
                theRead.Select(feature => (feature.ReferenceId, WhatItShows(answers.GetValueOrDefault(feature.Id), feature.Id))),
                Is.EqualTo(theRead.Select(feature => (feature.ReferenceId, WhatItShows(TheRowsSeededFor(feature.Id, parts), feature.Id)))),
                $"The reader answered {parts} with other rows than {oldRead} carried. Each choice must return exactly the completion rows, start rows and histograms its old read returned, so no reader sees a different forecast.");
        }

        [TestCaseSource(nameof(EveryChoiceAndWhatItMustLoad))]
        public void Load_exactly_the_parts_the_choice_names(string parts, bool itemStartLoaded, bool teamStartLoaded, bool histogramsLoaded)
        {
            var checkout = TheForecastsOf(AllFourItems(), parts)[checkoutId];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(checkout.CompletionForecastFor(atlas)?.TotalTrials, Is.EqualTo(200), $"{parts} must always bring the completion rows of the item.");
                Assert.That(checkout.WhenWorkBegins().Source == StartDateSource.Forecast, Is.EqualTo(itemStartLoaded), $"{parts} has the item's own start row loaded: {itemStartLoaded}.");
                Assert.That(checkout.StartForecastFor(atlas) is not null, Is.EqualTo(teamStartLoaded), $"{parts} has the start row of a team loaded: {teamStartLoaded}.");
                Assert.That(checkout.CompletionForecastFor(atlas)!.SimulationResult.Count > 0, Is.EqualTo(histogramsLoaded), $"{parts} has the histogram of the completion row loaded: {histogramsLoaded}.");
            }
        }

        [TestCaseSource(nameof(EveryChoice))]
        public void Answer_an_item_with_nothing_stored_and_an_unknown_item_with_an_empty_forecast(string parts)
        {
            const int NoSuchItem = 987654;

            var answers = TheForecastsOf([emptyId, NoSuchItem], parts);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answers.Keys, Is.EquivalentTo(new[] { emptyId, NoSuchItem }), $"{parts} must answer every id it is asked for, never leave one out.");
                Assert.That(WhatItShows(answers.GetValueOrDefault(emptyId), emptyId), Is.EqualTo(WhatItShows(ItemForecast.None(emptyId), emptyId)), $"{parts} must answer an item with no rows as an item with no forecast.");
                Assert.That(WhatItShows(answers.GetValueOrDefault(NoSuchItem), NoSuchItem), Is.EqualTo(WhatItShows(ItemForecast.None(NoSuchItem), NoSuchItem)), $"{parts} must answer an unknown item as an item with no forecast.");
            }
        }

        [TestCaseSource(nameof(EveryChoice))]
        public void Read_many_items_in_as_many_queries_as_one_item(string parts)
        {
            var queriesForOneItem = QueriesToRead([checkoutId], parts);

            var queriesForFourItems = QueriesToRead(AllFourItems(), parts);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(queriesForOneItem, Is.GreaterThan(0), $"Reading {parts} for one item sent no query, so there is nothing to compare.");
                Assert.That(queriesForFourItems, Is.EqualTo(queriesForOneItem), $"Reading {parts} for four items must cost the queries of one item, so a list of features does not turn into a query per feature.");
            }
        }

        [TestCaseSource(nameof(EveryChoice))]
        public void Answer_nothing_when_no_item_is_asked_for(string parts)
        {
            var answers = TheForecastsOf([], parts);

            Assert.That(answers, Is.Empty, $"{parts} asked for no items must answer no items.");
        }

        private int QueriesToRead(IReadOnlyCollection<int> ids, string parts)
        {
            selects.Reset();
            TheForecastsOf(ids, parts);
            return selects.Count;
        }

        private IReadOnlyDictionary<int, ItemForecast> TheForecastsOf(IReadOnlyCollection<int> ids, string parts)
        {
            var port = typeof(ForecastingModule).Assembly.GetType(ReaderPort);
            var choices = typeof(ForecastingModule).Assembly.GetType(PartsChoice);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(port, Is.Not.Null, "The forecast reader port does not exist in Forecasting's contracts. Add IItemForecastReader there so readers can ask for the forecast of an item without the Feature.");
                Assert.That(choices, Is.Not.Null, "The choice of parts does not exist in Forecasting's contracts. Add ForecastParts there so each reader can name the rows it needs.");
            }

            using var scope = harness.NewScope();
            var reader = scope.ServiceProvider.GetService(port!);

            Assert.That(reader, Is.Not.Null, "The forecast reader is not registered by the Forecasting module. Register IItemForecastReader in ForecastingModule so a reader can resolve it.");

            var choice = ChoiceNamed(choices!, parts);
            var answer = port!.GetMethod("ForecastsOf")!.Invoke(reader, [ids, choice]);

            if (answer is Task pending)
            {
                pending.GetAwaiter().GetResult();
                answer = pending.GetType().GetProperty("Result")!.GetValue(pending);
            }

            return (IReadOnlyDictionary<int, ItemForecast>)answer!;
        }

        private static object ChoiceNamed(Type choices, string name)
            => choices.IsEnum
                ? Enum.Parse(choices, name)
                : (choices.GetProperty(name)?.GetValue(null) ?? choices.GetField(name)?.GetValue(null))!;

        private IReadOnlyList<Feature> TheReadItReplaces(string oldRead)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var features = new FeatureRepository(context, InTheOrderTheyComeIn(), NullLogger<FeatureRepository>.Instance);

            return oldRead switch
            {
                EveryFeatureById => features.FeaturesWithIds(AllFourItems()),
                TheFeaturesOfThePortfolioForTheList => features.FeaturesOfPortfolio(portfolioId),
                TheFeaturesOfThePortfolio => [.. new PortfolioRepository(context, NullLogger<PortfolioRepository>.Instance).GetById(portfolioId)!.Features],
                TheFeaturesOfTheDelivery => [.. new DeliveryRepository(context, NullLogger<DeliveryRepository>.Instance).GetById(deliveryId)!.Features],
                TheFeaturesTheTeamsWorkOn => features.FeaturesWorkedOnBy([atlas.Id, borealis.Id]),
                TheWholeGraphWithoutHistograms => features.WholeGraphWithoutHistograms(),
                _ => throw new ArgumentOutOfRangeException(nameof(oldRead), oldRead, "No such read."),
            };
        }

        private static IFeatureOrdering InTheOrderTheyComeIn()
        {
            var ordering = new Mock<IFeatureOrdering>();
            ordering.Setup(order => order.Order(It.IsAny<IEnumerable<Feature>>())).Returns((IEnumerable<Feature> features) => features);

            return ordering.Object;
        }

        private int[] AllFourItems() => [checkoutId, searchId, planningId, emptyId];

        // What a reader can see of an item's forecast: the folded completion, where work begins, and for each team its
        // completion row and its start row, each with its runs and its histogram.
        private string WhatItShows(ItemForecast? forecast, int itemId)
        {
            if (forecast is null)
            {
                return $"item {itemId} has no answer";
            }

            var begins = forecast.WhenWorkBegins();
            var perTeam = new[] { atlas, borealis }
                .Select(team => $"team {team.Id}: completion {RowOf(forecast.CompletionForecastFor(team))}, start {RowOf(forecast.StartForecastFor(team))}");

            return string.Join(" | ", perTeam.Prepend($"folded {RowOf(forecast.Completion())}, begins {begins.Source} {RowOf(begins.Forecast)}"));
        }

        private static string RowOf(ForecastBase? row)
            => row is null
                ? "none"
                : $"{row.TotalTrials} runs made {row.CreationTime:O} [{string.Join(",", row.SimulationResult.Select(day => $"{day.Key}:{day.Value}"))}]";

        private async Task SeedFourItemsInOnePortfolio()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var team1 = new Team { Name = "Atlas", WorkTrackingSystemConnection = AConnection("Atlas") };
            var team2 = new Team { Name = "Borealis", WorkTrackingSystemConnection = AConnection("Borealis") };
            context.Teams.AddRange(team1, team2);
            await context.SaveChangesAsync();
            var portfolio = new Portfolio { Name = "Payments", WorkTrackingSystemConnection = AConnection("Payments") };

            var checkout = AnItem("Checkout", "CHECKOUT-1", "1", (team1, 3), (team2, 2));
            var search = AnItem("Search", "SEARCH-1", "2", (team1, 1));
            var planning = AnItem("Planning", "PLANNING-1", "3", (team2, 4));
            var empty = AnItem("Empty", "EMPTY-1", "4", (team1, 1));

            var features = new[] { checkout, search, planning, empty };
            Array.ForEach(features, feature => feature.Portfolios.Add(portfolio));

            var delivery = new Delivery("Release", WhenItWasSimulated.AddDays(60), 0) { Portfolio = portfolio };
            delivery.ReplaceFeatures([checkout, search]);

            context.Features.AddRange(features);
            context.Deliveries.Add(delivery);
            await context.SaveChangesAsync();

            // The rows name their item and team by id, so they are stored once both have one.
            Seed(checkout,
                [ACompletion(team1, 200, new() { [10] = 120, [14] = 80 }), ACompletion(team2, 200, new() { [12] = 200 })],
                [AStart(null, 200, new() { [2] = 150, [4] = 50 }), AStart(team1, 200, new() { [1] = 200 }), AStart(team2, 200, new() { [3] = 200 })]);
            Seed(search, [ACompletion(team1, 100, new() { [7] = 100 })], [AStart(null, 100, new() { [1] = 100 })]);
            Seed(planning, [], [AStart(null, 50, new() { [5] = 50 }), AStart(team2, 50, new() { [6] = 50 })]);
            await context.SaveChangesAsync();

            void Seed(Feature item, List<WhenForecast> completion, List<StartForecast> starts)
            {
                completion.ForEach(row => row.FeatureId = item.Id);
                starts.ForEach(row => row.FeatureId = item.Id);
                context.Set<WhenForecast>().AddRange(completion);
                context.Set<StartForecast>().AddRange(starts);
                seeded[item.Id] = (completion, starts);
            }

            (atlas, borealis) = (new Team { Id = team1.Id, Name = team1.Name }, new Team { Id = team2.Id, Name = team2.Name });
            (checkoutId, searchId, planningId, emptyId) = (checkout.Id, search.Id, planning.Id, empty.Id);
            (portfolioId, deliveryId) = (portfolio.Id, delivery.Id);
        }

        private static Feature AnItem(string name, string referenceId, string order, params (Team Team, int Remaining)[] work)
            => new(work.Select(unit => (unit.Team, unit.Remaining, unit.Remaining))) { Name = name, ReferenceId = referenceId, Order = order };

        private static WhenForecast ACompletion(Team team, int runs, Dictionary<int, int> histogram)
        {
            var row = new WhenForecast { TeamId = team.Id, TotalTrials = runs, CreationTime = WhenItWasSimulated.AddHours(histogram.Keys.Min()) };
            row.SimulationResults.AddRange(histogram.Select(day => new IndividualSimulationResult { Key = day.Key, Value = day.Value }));

            return row;
        }

        private static StartForecast AStart(Team? team, int runs, Dictionary<int, int> histogram)
            => new(histogram, team, runs, WhenItWasSimulated.AddHours(histogram.Keys.Min()));

        // The rows each old read gave: the completion rows always, the item's own start row and the team start rows
        // where the read loaded them, and the histograms unless the read left them out.
        private ItemForecast TheRowsSeededFor(int itemId, string parts)
        {
            var (completion, starts) = seeded.GetValueOrDefault(itemId, ([], []));
            var withHistograms = parts is CompletionAndStarts or CompletionAndItemStart or Completion;
            var itemStart = parts is CompletionAndStarts or CompletionAndItemStart or CompletionAndStartsWithoutHistograms;
            var teamStarts = parts is CompletionAndStarts or CompletionAndStartsWithoutHistograms;

            return new ItemForecast(
                itemId,
                [.. completion.Select(row => withHistograms ? row : new WhenForecast { TeamId = row.TeamId, FeatureId = row.FeatureId, TotalTrials = row.TotalTrials, CreationTime = row.CreationTime, NumberOfItems = row.NumberOfItems })],
                [.. starts
                    .Where(row => row.TeamId is null ? itemStart : teamStarts)
                    .Select(row => withHistograms ? row : new StartForecast { TeamId = row.TeamId, FeatureId = row.FeatureId, TotalTrials = row.TotalTrials, CreationTime = row.CreationTime })]);
        }

        private static WorkTrackingSystemConnection AConnection(string owner)
            => new() { Name = $"{owner} Connection", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = "pat" };

        private sealed class SelectCounter : DbCommandInterceptor
        {
            private int count;

            public int Count => Volatile.Read(ref count);

            public void Reset() => Interlocked.Exchange(ref count, 0);

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                NoteItIfItReads(command);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                NoteItIfItReads(command);
                return ValueTask.FromResult(result);
            }

            private void NoteItIfItReads(DbCommand command)
            {
                if (command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
                {
                    Interlocked.Increment(ref count);
                }
            }
        }
    }
}
