using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Tests.TestDoubles;

namespace Lighthouse.Backend.Tests.Modules.Promises.Application
{
    public class DeliveryContentsTest
    {
        [Test]
        public void An_item_above_the_Teams_counts_the_items_below_it_and_never_also_its_own_Work_Items()
        {
            var upperItem = new Feature { Id = 7 };
            upperItem.FeatureWork.Add(new FeatureWork { TeamId = 1, TotalWorkItems = 10, RemainingWorkItems = 10 });
            var delivery = new Delivery { Id = 1, Name = "Q1 Release", Date = TestToday.FrozenNow.UtcDateTime.AddDays(30) };
            delivery.Hold([upperItem]);
            var outlooks = new Dictionary<int, UpperItemOutlook>
            {
                [upperItem.Id] = new(CompletionOutlook.NothingLeft, null, ItemsBelow: 4, ItemsBelowDone: 1, SizeBelow: 0, LeafUnitsBelow: []),
            };

            var contents = new DeliveryContents(delivery, [upperItem], new Dictionary<int, ItemForecast>(), outlooks);

            Assert.That(contents.Work(), Is.EqualTo((Total: 4, Remaining: 3)));
        }
    }

    /// <summary>
    /// A Delivery on the level above the items right above the Teams. It holds one item whose only open item below is
    /// forecast for one Team: half of the simulated runs finish on day 5 and half on day 50, so a Delivery dated about
    /// twenty working days out has an even chance.
    /// </summary>
    public static class ADeliveryAboveTheItemsRightAboveTheTeams
    {
        public static readonly DateOnly Today = new(2026, 10, 2);

        public static readonly BlackoutPeriod[] NoBlackoutPeriods = [];

        public static readonly Team Payments = new() { Id = 1, Name = "Payments" };

        /// <summary>Half the runs are done by the Delivery date and half are not.</summary>
        public const double EvenChance = 50.0;

        public const int ItemAboveTheTeamsId = 30;

        private const int ItemBelowId = 21;

        private static readonly Dictionary<int, int> HalfOnDayFiveHalfOnDayFifty = new() { [5] = 50, [50] = 50 };

        /// <summary>The item above the Teams holds no Work Items of its own, as a synced item above the Teams never does.</summary>
        public static DeliveryContents WhoseItemHoldsNoWorkItemsOfItsOwn() => ContentsHolding(new Feature { Id = ItemAboveTheTeamsId, ReferenceId = "INI-1", Name = "Checkout" });

        /// <summary>The item above the Teams still carries Work Items of its own, all of them done, so it is listed in the per-item breakdown.</summary>
        public static DeliveryContents WhoseItemStillCarriesDoneWorkItemsOfItsOwn()
        {
            var item = new Feature { Id = ItemAboveTheTeamsId, ReferenceId = "INI-1", Name = "Checkout" };
            item.FeatureWork.Add(new FeatureWork { TeamId = Payments.Id, TotalWorkItems = 2, RemainingWorkItems = 0 });

            return ContentsHolding(item);
        }

        /// <summary>Every run of the item below finishes on day 5, well before the Delivery date.</summary>
        public static DeliveryContents WhoseBlendedDatesEndBeforeTheDeliveryDate()
            => ContentsHolding(AnItemWithoutWorkItems(), new Dictionary<int, int> { [5] = 100 });

        /// <summary>The item's outlook is given rather than blended from a forecast row: no forecast, or nothing left.</summary>
        public static DeliveryContents WhoseItemHasTheOutlook(CompletionOutlook outlook)
        {
            var item = AnItemWithoutWorkItems();
            var outlooks = new Dictionary<int, UpperItemOutlook>
            {
                [item.Id] = new(outlook, null, ItemsBelow: 2, ItemsBelowDone: 0, SizeBelow: 0, LeafUnitsBelow: [Payments.Id]),
            };
            var delivery = new Delivery("Release", new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc), 1);
            delivery.Hold([item]);

            return new DeliveryContents(delivery, [item], new Dictionary<int, ItemForecast>(), outlooks);
        }

        private static Feature AnItemWithoutWorkItems() => new() { Id = ItemAboveTheTeamsId, ReferenceId = "INI-1", Name = "Checkout" };

        private static DeliveryContents ContentsHolding(Feature itemAboveTheTeams) => ContentsHolding(itemAboveTheTeams, HalfOnDayFiveHalfOnDayFifty);

        private static DeliveryContents ContentsHolding(Feature itemAboveTheTeams, Dictionary<int, int> runsOfTheItemBelow)
        {
            var rowOfTheItemBelow = new WhenForecast(runsOfTheItemBelow)
            {
                TeamId = Payments.Id,
                NumberOfItems = 3,
                HasSufficientData = true,
                TotalTrials = 100,
            };
            var forecasts = new Dictionary<int, ItemForecast>
            {
                [ItemBelowId] = new(ItemBelowId, [rowOfTheItemBelow], []),
            };
            var outlooks = new Dictionary<int, UpperItemOutlook>
            {
                [itemAboveTheTeams.Id] = new(
                    CompletionOutlook.Forecast([new ForecastRow(ItemBelowId, Payments.Id, runsOfTheItemBelow)]),
                    rowOfTheItemBelow,
                    ItemsBelow: 2,
                    ItemsBelowDone: 0,
                    SizeBelow: 0,
                    LeafUnitsBelow: [Payments.Id]),
            };
            var delivery = new Delivery("Release", new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc), 1);
            delivery.Hold([itemAboveTheTeams]);

            return new DeliveryContents(delivery, [itemAboveTheTeams], forecasts, outlooks);
        }
    }
}
