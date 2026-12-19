using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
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
        public void An_item_above_the_Teams_has_the_chance_blended_from_the_items_below_it()
        {
            var contents = ADeliveryAboveTheItemsRightAboveTheTeams.WhoseItemStillCarriesDoneWorkItemsOfItsOwn();

            var metrics = contents.Metrics(ADeliveryAboveTheItemsRightAboveTheTeams.Today, ADeliveryAboveTheItemsRightAboveTheTeams.NoBlackoutPeriods, 50, 95);

            var item = metrics.FeatureBreakdown.Single(feature => feature.ReferenceId == "INI-1");
            Assert.That(
                item.Likelihood,
                Is.EqualTo(ADeliveryAboveTheItemsRightAboveTheTeams.EvenChance),
                $"The item above the Teams showed a {item.Likelihood} % chance, but half the runs of the item below it finish after the Delivery date. " +
                "Its chance must be blended from the items below it, as its dates are, not read from its own done Work Items.");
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
