using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Models
{
    [TestFixture]
    public class LevelDefaultsTest
    {
        [Test]
        public void Defaults_holding_the_same_values_in_objects_of_their_own_are_equal()
        {
            var one = EverySettingSet();
            var another = EverySettingSet();

            Assert.That(one, Is.EqualTo(another));
        }

        [Test]
        public void Defaults_that_differ_in_the_size_estimate_field_alone_are_not_equal()
        {
            Assert.That(EverySettingSet() with { SizeEstimateFieldId = 999 }, Is.Not.EqualTo(EverySettingSet()));
        }

        private static LevelDefaults EverySettingSet()
            => new(ParentSources.FromTheLegacyField(101), new EstimationBundle(102, "points", false, []), 103, 104, 105);
    }
}
