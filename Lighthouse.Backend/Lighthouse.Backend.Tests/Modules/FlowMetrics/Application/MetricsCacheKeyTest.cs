using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// What the key itself has to guarantee beyond the caches' own test: the digits of a level and of a number never run
    /// into each other, and two metrics of one unit never overwrite each other.
    /// </summary>
    [TestFixture]
    public class MetricsCacheKeyTest
    {
        private const string Throughput = "Throughput_2026-08-18_2026-09-16";

        private const string CycleTimes = "CycleTimePercentiles_2026-08-18_2026-09-16_Def_7";

        private static readonly int[] ThreeAndSix = [3, 6];

        private static readonly int[] SixAndThree = [6, 3];

        private static readonly int[] ThirtySix = [36];

        [Test]
        public void Units_whose_level_and_number_read_alike_when_joined_have_different_keys()
        {
            var twelveOnTheFirstLevel = new UnitId(LevelId.FromNumber(1), 12);
            var twoOnTheEleventhLevel = new UnitId(LevelId.FromNumber(11), 2);

            Assert.That(MetricsCacheKey.For(twelveOnTheFirstLevel, Throughput), Is.Not.EqualTo(MetricsCacheKey.For(twoOnTheEleventhLevel, Throughput)),
                "The two units would be served each other's numbers.");
        }

        [Test]
        public void Two_metrics_of_a_unit_have_different_keys()
        {
            var unit = new UnitId(LevelId.FromNumber(1), 3);

            Assert.That(MetricsCacheKey.For(unit, Throughput), Is.Not.EqualTo(MetricsCacheKey.For(unit, CycleTimes)), "The two metrics would overwrite each other.");
        }

        [Test]
        public void A_choice_of_items_is_part_of_the_key_and_its_order_is_not()
        {
            var threeAndSix = MetricsCacheKey.SelectionCacheSuffix(ThreeAndSix);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(threeAndSix, Is.Not.EqualTo(MetricsCacheKey.SelectionCacheSuffix(ThirtySix)), "The metric of one choice would be served for the other.");
                Assert.That(threeAndSix, Is.EqualTo(MetricsCacheKey.SelectionCacheSuffix(SixAndThree)));
            }
        }
    }
}
