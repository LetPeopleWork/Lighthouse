using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The metrics of every unit are remembered side by side in one cache, under the same metric names. So the key has
    /// to tell any two units apart, also when their numbers are the same or one number starts with the other, and the
    /// prefix that drops a unit's metrics has to reach all of its own and none of another unit's.
    /// </summary>
    [TestFixture]
    public class MetricsCacheKeyTest
    {
        private const string Throughput = "Throughput_2026-08-18_2026-09-16";

        private const string CycleTimes = "CycleTimePercentiles_2026-08-18_2026-09-16_Def_7";

        [TestCaseSource(nameof(UnitsThatAreEasyToMixUp))]
        public void Two_units_never_share_a_key_and_the_prefix_of_one_never_reaches_the_other(UnitId one, UnitId other)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(MetricsCacheKey.For(one, Throughput), Is.Not.EqualTo(MetricsCacheKey.For(other, Throughput)), "The two units would be served each other's numbers.");
                Assert.That(MetricsCacheKey.For(one, Throughput), Does.Not.StartWith(MetricsCacheKey.PrefixFor(other)), "Dropping the second unit would also drop the first.");
                Assert.That(MetricsCacheKey.For(other, Throughput), Does.Not.StartWith(MetricsCacheKey.PrefixFor(one)), "Dropping the first unit would also drop the second.");
            }
        }

        [TestCaseSource(nameof(AUnitOnEachLevel))]
        public void The_prefix_of_a_unit_reaches_every_metric_of_its_own(UnitId unit)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(MetricsCacheKey.For(unit, Throughput), Does.StartWith(MetricsCacheKey.PrefixFor(unit)));
                Assert.That(MetricsCacheKey.For(unit, CycleTimes), Does.StartWith(MetricsCacheKey.PrefixFor(unit)));
                Assert.That(MetricsCacheKey.For(unit, Throughput), Is.Not.EqualTo(MetricsCacheKey.For(unit, CycleTimes)), "Two metrics of the unit would overwrite each other.");
            }
        }

        private static IEnumerable<TestCaseData> UnitsThatAreEasyToMixUp()
        {
            yield return new TestCaseData(LeafUnit(3), UnitOnLevel(2, 3)).SetArgDisplayNames("leaf unit 3", "unit 3 on level 2");
            yield return new TestCaseData(UnitOnLevel(2, 3), UnitOnLevel(3, 3)).SetArgDisplayNames("unit 3 on level 2", "unit 3 on level 3");
            yield return new TestCaseData(LeafUnit(1), LeafUnit(11)).SetArgDisplayNames("leaf unit 1", "leaf unit 11");
            yield return new TestCaseData(LeafUnit(12), UnitOnLevel(11, 2)).SetArgDisplayNames("leaf unit 12", "unit 2 on level 11");
        }

        private static IEnumerable<TestCaseData> AUnitOnEachLevel()
        {
            yield return new TestCaseData(LeafUnit(3)).SetArgDisplayNames("leaf unit");
            yield return new TestCaseData(UnitOnLevel(2, 3)).SetArgDisplayNames("unit on level 2");
            yield return new TestCaseData(UnitOnLevel(3, 3)).SetArgDisplayNames("unit on level 3");
        }

        private static UnitId LeafUnit(int number) => UnitOnLevel(1, number);

        private static UnitId UnitOnLevel(int level, int number) => new(LevelId.FromNumber(level), number);
    }
}
