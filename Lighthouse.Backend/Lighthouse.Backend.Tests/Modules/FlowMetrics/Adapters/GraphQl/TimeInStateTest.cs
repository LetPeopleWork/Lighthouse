using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Adapters.GraphQl
{
    public class TimeInStateTest
    {
        [Test]
        public void An_item_that_is_gone_since_the_times_were_worked_out_is_left_out()
        {
            var row = FlowItem.Of(new WorkItem { Id = 2 }, new FakeLighthouseClock(TestToday.FrozenNow));
            var time = new CumulativeStateTimeItemsDto("Review", [TimeOf(1, 5), TimeOf(2, 3)]);

            var answer = TimeInState.Of(time, new Dictionary<int, FlowItem> { [2] = row });

            Assert.That(answer.Items, Is.EqualTo(new[] { new TimeOfItemInState(row, 3) }));
        }

        private static CumulativeStateTimeItemDto TimeOf(int item, double days) => new()
        {
            WorkItemId = item,
            ReferenceId = $"ITEM-{item}",
            Title = "Item",
            Type = "Story",
            State = "Done",
            StateCategory = "Done",
            DaysContributed = days,
        };
    }
}
