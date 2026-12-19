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
}
