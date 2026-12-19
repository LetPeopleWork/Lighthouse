using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Tests.Modules.Promises.Application;
using Lighthouse.Backend.Tests.TestDoubles;

namespace Lighthouse.Backend.Tests.Modules.Promises.Domain
{
    public class DeliveryMetricsTest
    {
        private static readonly DateOnly Today = new(2026, 10, 2);

        private static readonly BlackoutPeriod[] NoBlackoutPeriods = [];

        private static readonly bool[] OnlyTheNinetyFifthBeyond = [false, true];

        private static readonly string[] OnlyTheFeatureWithWork = ["BIL-1"];

        private static readonly Team Payments = new() { Id = 1, Name = "Payments" };

        [Test]
        public void A_percentile_more_runs_must_reach_than_finished_is_beyond_the_horizon()
        {
            // Six runs in ten finished by day 5: the 50th percentile has a day, the 95th does not.
            var billing = FeatureWithForecast(1, "BIL-1", new WhenForecast(new Dictionary<int, int> { [5] = 60 })
            {
                TeamId = Payments.Id,
                NumberOfItems = 3,
                HasSufficientData = true,
                TotalTrials = 100,
            });

            var metrics = MetricsOf(billing);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics.WhenDistribution.Select(percentile => percentile.BeyondHorizon), Is.EqualTo(OnlyTheNinetyFifthBeyond));
                Assert.That(metrics.WhenDistribution.Select(percentile => percentile.HorizonYears), Is.All.EqualTo(ForecastHorizon.Years));
            }
        }

        [Test]
        public void A_Feature_without_any_Work_Items_is_left_out_of_the_breakdown()
        {
            var billing = FeatureWithForecast(1, "BIL-1", new WhenForecast(new Dictionary<int, int> { [5] = 100 })
            {
                TeamId = Payments.Id,
                NumberOfItems = 3,
                HasSufficientData = true,
            });
            var empty = new Feature { Id = 2, ReferenceId = "BIL-2", StateCategory = StateCategories.Done };

            var metrics = MetricsOf(billing, empty);

            Assert.That(metrics.FeatureBreakdown.Select(feature => feature.ReferenceId), Is.EqualTo(OnlyTheFeatureWithWork));
        }

        [Test]
        public void Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid()
        {
            var contents = ADeliveryAboveTheItemsRightAboveTheTeams.WhoseItemFollowsItsChildItems();
            var today = ADeliveryAboveTheItemsRightAboveTheTeams.Today;
            var noBlackoutPeriods = ADeliveryAboveTheItemsRightAboveTheTeams.NoBlackoutPeriods;

            var stored = contents.Metrics(today, noBlackoutPeriods, 50, 95).FeatureBreakdown.SingleOrDefault(feature => feature.ReferenceId == "INI-1");

            Assert.That(
                stored,
                Is.Not.Null,
                "The stored per-item list left out the Delivery's item. " +
                "Every item of the Delivery, on any level, must be kept in the daily snapshot and the archive record, with the chance of its child items.");
            var shownInTheGrid = DeliveryWithLikelihoodDto.FromDelivery(contents, today, noBlackoutPeriods, NamesOfTheTeams.Of([ADeliveryAboveTheItemsRightAboveTheTeams.Payments]))
                .FeatureLikelihoods.Single(feature => feature.FeatureId == ADeliveryAboveTheItemsRightAboveTheTeams.ItemAboveTheTeamsId).LikelihoodPercentage;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    stored!.Likelihood,
                    Is.EqualTo(ADeliveryAboveTheItemsRightAboveTheTeams.EvenChance),
                    $"The stored item had a {stored.Likelihood} % chance, but half the runs of its child item finish after the Delivery date; its chance must come from its child items.");
                Assert.That(stored.Likelihood, Is.EqualTo(shownInTheGrid), "The stored list and the grid must show the same chance for the same item.");
            }
        }

        [Test]
        public void An_item_above_the_Teams_is_stored_with_its_size_and_progress_counted_from_its_child_items()
        {
            var item = new Feature { Id = 30, ReferenceId = "INI-1", Name = "Checkout" };
            var delivery = new Delivery("Release", new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc), 1);
            delivery.Hold([item]);
            var outlooks = new Dictionary<int, UpperItemOutlook>
            {
                [item.Id] = new(CompletionOutlook.NothingLeft, null, ItemsBelow: 4, ItemsBelowDone: 1, SizeBelow: 0, LeafUnitsBelow: [Payments.Id]),
            };

            var stored = new DeliveryContents(delivery, [item], new Dictionary<int, ItemForecast>(), outlooks)
                .Metrics(Today, NoBlackoutPeriods, 50, 95).FeatureBreakdown.Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored.TotalItems, Is.EqualTo(4), "An item above the Teams is as big as the number of its child items one level below.");
                Assert.That(stored.Completion, Is.EqualTo(25.0), "One of its four child items is done, so a quarter of the item is.");
            }
        }

        private static Feature FeatureWithForecast(int id, string referenceId, WhenForecast row)
        {
            var feature = new Feature([(Payments, 3, 5)]) { Id = id, ReferenceId = referenceId };
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([row]);

            return feature;
        }

        private static DeliveryMetricsProjection MetricsOf(params Feature[] features)
        {
            var delivery = new Delivery("Release", new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc), 1);
            delivery.Hold(features);

            return ContentsOfADelivery.Of(delivery).Metrics(Today, NoBlackoutPeriods, 50, 95);
        }
    }
}
