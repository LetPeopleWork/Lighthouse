using Lighthouse.Backend.Models.Staleness;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Adapters.GraphQl
{
    public class FlowItemStalenessTest
    {
        [TestCase(StaleReasonKind.TimeInState, FlowItemStaleReasonKind.TimeInState)]
        [TestCase(StaleReasonKind.BlockedDuration, FlowItemStaleReasonKind.BlockedDuration)]
        [TestCase(StaleReasonKind.TimeInStateWhileBlocked, FlowItemStaleReasonKind.TimeInStateWhileBlocked)]
        public void Each_kind_of_reason_keeps_its_word(StaleReasonKind kind, FlowItemStaleReasonKind expected)
            => Assert.That(FlowItemStaleness.Of(new StalenessVerdict(true, [new StaleReason(kind, 4, null)])).Reasons.Single().Kind, Is.EqualTo(expected));

        [Test]
        public void An_item_nobody_judges_is_not_stale()
        {
            var staleness = FlowItemStaleness.Of(null);

            Assert.That((staleness.IsStale, staleness.Reasons.Count), Is.EqualTo((false, 0)));
        }
    }
}
