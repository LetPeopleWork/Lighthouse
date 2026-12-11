using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Contracts
{
    /// <summary>Two throughputs are the same when each day holds the same items, whatever order a day lists them in.</summary>
    [TestFixture]
    public class ThroughputTest
    {
        private static Throughput Of(params int[][] idsPerDay)
            => new([.. idsPerDay.Select(IReadOnlyList<WorkItemBase> (ids) => [.. ids.Select(id => new WorkItemBase { Id = id })])]);

        [Test]
        public void A_day_listing_the_same_items_in_another_order_is_the_same_throughput()
        {
            var one = Of([1, 2, 3], [4]);
            var other = Of([3, 1, 2], [4]);

            var same = one.Equals(other);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(same, Is.True);
                Assert.That(one.GetHashCode(), Is.EqualTo(other.GetHashCode()));
            }
        }

        [Test]
        public void Nothing_is_the_same_as_a_throughput()
        {
            var same = Of([1]).Equals((Throughput?)null);

            Assert.That(same, Is.False);
        }

        [Test]
        public void A_throughput_that_only_goes_on_for_more_days_is_another_one()
        {
            var shorter = Of([1], [2]);
            var longer = Of([1], [2], []);

            var forward = shorter.Equals(longer);
            var backward = longer.Equals(shorter);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forward, Is.False);
                Assert.That(backward, Is.False);
            }
        }

        [Test]
        public void The_same_number_of_items_on_a_day_is_another_throughput_when_the_items_differ()
        {
            var same = Of([1, 2]).Equals(Of([1, 3]));

            Assert.That(same, Is.False);
        }

        [Test]
        public void One_day_alike_does_not_make_two_throughputs_the_same()
        {
            var same = Of([1], [2]).Equals(Of([1], [3]));

            Assert.That(same, Is.False);
        }

        [Test]
        public void The_same_items_split_over_days_differently_hash_differently()
        {
            Assert.That(Of([1, 2]).GetHashCode(), Is.Not.EqualTo(Of([1], [2]).GetHashCode()));
        }

        [Test]
        public void Other_items_on_a_day_hash_differently_though_the_counts_are_the_same()
        {
            Assert.That(Of([1]).GetHashCode(), Is.Not.EqualTo(Of([2]).GetHashCode()));
        }
    }
}
