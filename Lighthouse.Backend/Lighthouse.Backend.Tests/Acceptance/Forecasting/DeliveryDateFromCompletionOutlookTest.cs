using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.Forecasting
{
    /// <summary>
    /// A Delivery's date comes from one completion outlook of the Features it holds. A part that cannot be forecast means
    /// no date, and the read names why: a Team that must still finish but has no forecast, or an open Feature that has no
    /// Work Items and is not given a default size. A finished Feature without Work Items counts as nothing left, and a
    /// Delivery whose Features all have Work Items and forecasts keeps the date and likelihood it had before.
    ///
    /// Northwind Platform's Features are Checkout redesign (Atlas, 5 Work Items left, done on day 10 in 30 of 100 runs,
    /// day 20 in 40 and day 30 in 30), Search revamp (Borealis, 3 left, day 15 in 50 runs and day 25 in 50), Legacy
    /// cleanup (finished, no Work Items), Gift cards (open, no Work Items, no default size) and Loyalty points (Comet,
    /// 4 left, no forecast yet). Today is 2 October 2026 and no day is blacked out, so day N is N calendar days on.
    /// The scenarios read the Deliveries through the Delivery read over a database of their own, with no web host.
    /// </summary>
    [TestFixture]
    public class DeliveryDateFromCompletionOutlookTest
    {
        private static readonly DateOnly Today = new(2026, 10, 2);

        private static readonly DateTime TwentyFiveDaysOn = new(2026, 10, 27, 0, 0, 0, DateTimeKind.Utc);

        private static readonly int[] AskedPercentiles = [50, 85];

        private ServicePortHarness harness = null!;

        private NorthwindPlatform northwind = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            harness = new ServicePortHarness(RegisterTheDeliveryRead);
            northwind = GivenNorthwindPlatformWithItsFeatures();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task A_Delivery_whose_Features_all_have_Work_Items_and_forecasts_keeps_its_date_and_likelihood()
        {
            var delivery = GivenADeliveryDueIn25DaysHolding(northwind.CheckoutRedesign, northwind.SearchRevamp);

            var read = await WhenTheDeliveryIsRead(delivery);

            ThenTheDeliveryIsLikelyDoneOn(read, likelihood: 70, onDayAtHalfOfTheRuns: 25, onDayAt85PercentOfTheRuns: 30);
            ThenNoReasonIsNamed(read);
        }

        [Test]
        public async Task A_Delivery_holding_an_open_Feature_without_Work_Items_has_no_date_and_names_that_Feature()
        {
            var delivery = GivenADeliveryDueIn25DaysHolding(northwind.CheckoutRedesign, northwind.SearchRevamp, northwind.GiftCards);

            var read = await WhenTheDeliveryIsRead(delivery);

            ThenTheDeliveryHasNoDate(read);
            ThenTheReasonsNamedAre(read, new NoForecastReason.ItemHasNoWorkItems(northwind.GiftCards));
        }

        [Test]
        public async Task A_Delivery_holding_only_an_open_Feature_without_Work_Items_is_not_read_as_done_today()
        {
            var delivery = GivenADeliveryDueIn25DaysHolding(northwind.GiftCards);

            var read = await WhenTheDeliveryIsRead(delivery);

            ThenTheDeliveryHasNoDate(read);
            ThenTheReasonsNamedAre(read, new NoForecastReason.ItemHasNoWorkItems(northwind.GiftCards));
        }

        [Test]
        public async Task A_finished_Feature_without_Work_Items_counts_as_nothing_left_and_the_Delivery_keeps_its_date()
        {
            var delivery = GivenADeliveryDueIn25DaysHolding(northwind.CheckoutRedesign, northwind.SearchRevamp, northwind.LegacyCleanup);

            var read = await WhenTheDeliveryIsRead(delivery);

            ThenTheDeliveryIsLikelyDoneOn(read, likelihood: 70, onDayAtHalfOfTheRuns: 25, onDayAt85PercentOfTheRuns: 30);
            ThenNoReasonIsNamed(read);
        }

        [Test]
        public async Task A_Delivery_where_a_Team_beneath_has_no_forecast_has_no_date_and_names_that_Team()
        {
            var delivery = GivenADeliveryDueIn25DaysHolding(northwind.CheckoutRedesign, northwind.LoyaltyPoints);

            var read = await WhenTheDeliveryIsRead(delivery);

            ThenTheDeliveryHasNoDate(read);
            ThenTheReasonsNamedAre(read, new NoForecastReason.TeamHasNoForecast(northwind.Comet));
        }

        private static void RegisterTheDeliveryRead(IServiceCollection services)
        {
            services.AddForecasting();
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IFeatureWorkReader, FeatureWorkReader>();
            services.AddScoped<DeliveryContentsReader>();
        }

        private NorthwindPlatform GivenNorthwindPlatformWithItsFeatures()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Northwind tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            context.WorkTrackingSystemConnections.Add(connection);

            var atlas = ATeam("Atlas", connection);
            var borealis = ATeam("Borealis", connection);
            var comet = ATeam("Comet", connection);
            var platform = new Portfolio
            {
                Name = "Northwind Platform",
                StoredOn = connection,
                DataRetrievalValue = "project = NORTHWIND AND type = Epic",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["New"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            context.Teams.AddRange(atlas, borealis, comet);
            context.Portfolios.Add(platform);
            context.SaveChanges();

            var checkoutRedesign = AnOpenFeature("NW-1", "Checkout redesign");
            checkoutRedesign.AddOrUpdateWorkForTeam(atlas, 5, 8);
            var searchRevamp = AnOpenFeature("NW-2", "Search revamp");
            searchRevamp.AddOrUpdateWorkForTeam(borealis, 3, 6);
            var legacyCleanup = AFinishedFeature("NW-3", "Legacy cleanup");
            var giftCards = AnOpenFeature("NW-4", "Gift cards");
            var loyaltyPoints = AnOpenFeature("NW-5", "Loyalty points");
            loyaltyPoints.AddOrUpdateWorkForTeam(comet, 4, 4);
            context.Features.AddRange(checkoutRedesign, searchRevamp, legacyCleanup, giftCards, loyaltyPoints);
            context.SaveChanges();

            context.Set<WhenForecast>().Add(ACompletionForecast(checkoutRedesign, atlas, new Dictionary<int, int> { [10] = 30, [20] = 40, [30] = 30 }));
            context.Set<WhenForecast>().Add(ACompletionForecast(searchRevamp, borealis, new Dictionary<int, int> { [15] = 50, [25] = 50 }));
            context.SaveChanges();

            return new NorthwindPlatform(platform.Id, checkoutRedesign.Id, searchRevamp.Id, legacyCleanup.Id, giftCards.Id, loyaltyPoints.Id, comet.Id);
        }

        private int GivenADeliveryDueIn25DaysHolding(params int[] featureIds)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var delivery = new Delivery("Q4 release", TwentyFiveDaysOn, northwind.PortfolioId);
            delivery.ReplaceFeatures(featureIds);
            context.Deliveries.Add(delivery);
            context.SaveChanges();

            return delivery.Id;
        }

        private async Task<TheDeliveryRead> WhenTheDeliveryIsRead(int deliveryId)
        {
            using var scope = harness.NewScope();
            var delivery = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>().GetById(deliveryId)!;

            var contents = (await scope.ServiceProvider.GetRequiredService<DeliveryContentsReader>().ContentsOf([delivery])).Single();

            return new TheDeliveryRead(contents.Metrics(Today, [], AskedPercentiles), contents.ReasonsWithoutForecast());
        }

        private static void ThenTheDeliveryIsLikelyDoneOn(TheDeliveryRead read, double likelihood, int onDayAtHalfOfTheRuns, int onDayAt85PercentOfTheRuns)
        {
            var expectedDates = new[]
            {
                (Percentile: 50, Date: InstanceDay(onDayAtHalfOfTheRuns)),
                (Percentile: 85, Date: InstanceDay(onDayAt85PercentOfTheRuns)),
            };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    read.Metrics.LikelihoodPercentage,
                    Is.EqualTo(likelihood).Within(0.001),
                    $"The Delivery must be {likelihood} % likely by its date, as it was before its date came from the completion outlook; it read {read.Metrics.LikelihoodPercentage?.ToString() ?? "no likelihood"}. " +
                    "A Delivery whose Features all have Work Items and forecasts keeps its likelihood: blend the Teams' rows as before and leave the parts that have nothing left out.");
                Assert.That(
                    read.Metrics.WhenDistribution.Select(percentile => (percentile.Percentile, Date: percentile.ExpectedDate)),
                    Is.EqualTo(expectedDates),
                    "The Delivery must be done on day " + onDayAtHalfOfTheRuns + " in half of the runs and on day " + onDayAt85PercentOfTheRuns +
                    " in 85 % of them, as before. Join the Teams only when the date is shown, each Team's runs kept whole until then.");
            }
        }

        private static void ThenTheDeliveryHasNoDate(TheDeliveryRead read)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    read.Metrics.LikelihoodPercentage,
                    Is.Null,
                    $"The Delivery must have no likelihood, because a part of it cannot be forecast; it read {read.Metrics.LikelihoodPercentage} %. " +
                    "A part without a forecast stops the Delivery's date instead of being left out or read as finished.");
                Assert.That(
                    read.Metrics.WhenDistribution,
                    Is.Empty,
                    "The Delivery must show no date while a part of it cannot be forecast; it showed " +
                    string.Join(", ", read.Metrics.WhenDistribution.Select(percentile => $"{percentile.Percentile} %: {percentile.ExpectedDate:yyyy-MM-dd}")) + ".");
            }
        }

        private static void ThenTheReasonsNamedAre(TheDeliveryRead read, params NoForecastReason[] expected)
        {
            Assert.That(
                read.Reasons,
                Is.EquivalentTo(expected),
                $"The Delivery must name why it has no date: {string.Join(", ", expected.AsEnumerable())}; it named {Described(read.Reasons)}. " +
                "Each part that stops the date is named once, so the reader can see what to fix.");
        }

        private static void ThenNoReasonIsNamed(TheDeliveryRead read)
        {
            Assert.That(
                read.Reasons,
                Is.Empty,
                $"A Delivery that has a date must name no reason against one; it named {Described(read.Reasons)}.");
        }

        private static string Described(IReadOnlyList<NoForecastReason> reasons)
            => reasons.Count == 0 ? "none" : string.Join(", ", reasons);

        private static DateTime InstanceDay(int daysOn) => Today.AddDays(daysOn).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        private static Team ATeam(string name, WorkTrackingSystemConnection connection)
            => new()
            {
                Name = name,
                StoredOn = connection,
                DataRetrievalValue = $"project = NORTHWIND AND team = {name}",
                WorkItemTypes = ["Story"],
                ToDoStates = ["New"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            };

        private static Feature AnOpenFeature(string referenceId, string name)
            => new(new WorkItemBase
            {
                ReferenceId = referenceId,
                Name = name,
                Type = "Epic",
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                Order = referenceId,
            }, []);

        private static Feature AFinishedFeature(string referenceId, string name)
            => new(new WorkItemBase
            {
                ReferenceId = referenceId,
                Name = name,
                Type = "Epic",
                State = "Done",
                StateCategory = StateCategories.Done,
                Order = referenceId,
            }, []);

        private static WhenForecast ACompletionForecast(Feature feature, Team team, Dictionary<int, int> runsPerDay)
            => new(runsPerDay)
            {
                FeatureId = feature.Id,
                TeamId = team.Id,
                NumberOfItems = feature.FeatureWork.Sum(work => work.RemainingWorkItems),
                HasSufficientData = true,
                CreationTime = Today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            };

        private sealed record NorthwindPlatform(int PortfolioId, int CheckoutRedesign, int SearchRevamp, int LegacyCleanup, int GiftCards, int LoyaltyPoints, int Comet);

        private sealed record TheDeliveryRead(DeliveryMetricsProjection Metrics, IReadOnlyList<NoForecastReason> Reasons);
    }
}
