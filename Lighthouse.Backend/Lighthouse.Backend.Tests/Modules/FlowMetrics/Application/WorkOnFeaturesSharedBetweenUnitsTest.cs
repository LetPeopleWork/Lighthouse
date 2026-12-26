using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class WorkOnFeaturesSharedBetweenUnitsTest
    {
        private static readonly int[] OnlyTheOneWithOwnWorkLeft = [1];

        private UnitWorld world = null!;

        [SetUp]
        public void GiveTheScenarioItsUnits() => world = new UnitWorld();

        [TearDown]
        public void Forget() => world.Dispose();

        [Test]
        public void A_shared_Feature_is_open_for_a_leaf_unit_as_long_as_its_own_share_has_work_left()
        {
            Shared(1, ownOpen: 3, othersOpen: 0);
            Shared(2, ownOpen: 0, othersOpen: 5);

            var open = world.Get<IWorkOnFeatures>().WithOpenWork(world.LeafUnit);

            Assert.That(open.Select(feature => feature.Id), Is.EqualTo(OnlyTheOneWithOwnWorkLeft));
        }

        private void Shared(int id, int ownOpen, int othersOpen)
        {
            var feature = world.AStoredFeature(id);
            feature.AddOrUpdateWorkForTeam(world.LeafUnit, ownOpen, 5);
            feature.AddOrUpdateWorkForTeam(new Team { Id = 4, Name = "Leaf unit 4" }, othersOpen, 5);
        }
    }
}
