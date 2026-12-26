using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class UnitSizeMetricsPeriodBeforeTest
    {
        private UnitWorld world = null!;

        [SetUp]
        public void GiveTheScenarioItsUnits() => world = new UnitWorld();

        [TearDown]
        public void Forget() => world.Dispose();

        [Test]
        public void The_period_before_is_as_long_as_the_period_and_ends_the_day_before_it_starts()
        {
            Closed(1, size: 50, UnitWorld.At(2, 13));
            Closed(2, size: 6, UnitWorld.At(2, 14));
            Closed(3, size: 1, UnitWorld.At(3, 1));

            var comparison = ComparisonOf(UnitWorld.At(3, 1), UnitWorld.At(3, 15));

            Assert.That(Written(comparison), Is.EqualTo("50=1 | down from 6, 2026-02-14 – 2026-02-28"));
        }

        [Test]
        public void A_period_of_one_day_is_compared_with_the_day_before_it()
        {
            Closed(1, size: 90, UnitWorld.At(3, 8));
            Closed(2, size: 4, UnitWorld.At(3, 9));
            Closed(3, size: 3, UnitWorld.At(3, 10));

            var comparison = ComparisonOf(UnitWorld.At(3, 10), UnitWorld.At(3, 10));

            Assert.That(Written(comparison), Is.EqualTo("50=3 | down from 4, 2026-03-09 – 2026-03-09"));
        }

        private void Closed(int id, int size, DateTime closed) => world.AddLeafFeature(id, own: size, others: 0, StateCategories.Done, closed);

        private FeatureSizePercentilesInfoDto ComparisonOf(DateTime firstDay, DateTime lastDay)
            => world.Get<IUnitSizeMetrics>().PercentilesComparison(world.LeafUnit, firstDay, lastDay);

        private static string Written(FeatureSizePercentilesInfoDto info)
        {
            var median = info.Comparison.DetailRows!.Single(row => row.Label == "50th");
            return $"50={info.Percentiles.Single(value => value.Percentile == 50).Value} | {info.Comparison.Direction} from {median.PreviousValue}, {info.Comparison.PreviousLabel}";
        }
    }
}
