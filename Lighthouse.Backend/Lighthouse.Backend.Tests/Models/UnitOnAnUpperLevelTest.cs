using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Models
{
    [TestFixture]
    public class UnitOnAnUpperLevelTest
    {
        [Test]
        public void The_leaf_level_is_not_an_upper_level()
        {
            Assert.That(LevelId.Team.IsUpper, Is.False);
        }

        [TestCase(2, true)]
        [TestCase(3, false)]
        public void Only_a_unit_on_the_second_level_is_a_Portfolio(int level, bool isPortfolio)
        {
            Assert.That(new UnitId(new LevelId(level), 4).IsPortfolio, Is.EqualTo(isPortfolio));
        }

        [Test]
        public void An_upper_unit_is_not_placed_on_the_leaf_level()
        {
            var unit = new Portfolio { Name = "Checkout Revamp" };

            var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => unit.PlaceOnUpperLevel(LevelId.Team));

            Assert.That(refusal!.Message, Does.Contain("upper unit"), "The refusal says where an upper unit may sit.");
        }
    }
}
