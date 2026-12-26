using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class UnitThroughputTest
    {
        private UnitWorld world = null!;

        [SetUp]
        public void GiveEachUnitAFinishedItem()
        {
            world = new UnitWorld();
            Finish(1, 4);
        }

        [TearDown]
        public void Forget() => world.Dispose();

        private IUnitThroughput Throughput => world.Get<IUnitThroughput>();

        [TestCase(UnitLevel.Leaf)]
        [TestCase(UnitLevel.Upper)]
        public void The_throughput_of_a_unit_is_remembered_until_the_unit_is_dropped(UnitLevel level)
        {
            Unit unit = level == UnitLevel.Leaf ? world.LeafUnit : world.UpperUnit;
            string Asked() => Written(Throughput.Of(unit, UnitWorld.At(3, 1), UnitWorld.At(3, 7)));
            var before = Asked();

            Finish(2, 5);
            var remembered = Asked();
            world.Drop(unit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(remembered, Is.EqualTo(before));
                Assert.That((before, Asked()), Is.EqualTo(("0 0 0 1 0 0 0", "0 0 0 1 1 0 0")));
            }
        }

        [Test]
        public void The_throughput_without_blackout_days_of_a_leaf_unit_is_remembered_until_the_unit_is_dropped()
        {
            string Asked() => Written(Throughput.WithoutBlackoutDays(world.LeafUnit, UnitWorld.At(3, 1), UnitWorld.At(3, 7)));
            var before = Asked();

            world.BlackoutDays.Add(new BlackoutPeriod(new DateOnly(2026, 3, 4), new DateOnly(2026, 3, 4), "Offsite"));
            var remembered = Asked();
            world.Drop(world.LeafUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(remembered, Is.EqualTo(before));
                Assert.That((before, Asked()), Is.EqualTo(("0 0 0 1 0 0", "0 0 0 0 0")));
            }
        }

        private void Finish(int id, int day)
        {
            world.AddWorkItem(id, UnitWorld.At(3, 1), [("Build", UnitWorld.At(3, 2)), ("Closed", UnitWorld.At(3, day))]);
            world.AddUpperFeatureThatWent(id, UnitWorld.At(3, 1), ("Build", UnitWorld.At(3, 2)), ("Closed", UnitWorld.At(3, day)));
        }

        private static string Written(Throughput throughput) => string.Join(' ', throughput.CountPerDay);
    }
}
