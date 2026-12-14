using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Models
{
    public class UnitIdTest
    {
        [Test]
        public void Role_OfATeam_IsTheLeaf()
        {
            Assert.That(UnitId.ForTeam(4).Role, Is.EqualTo(LevelRole.Leaf));
        }

        [Test]
        public void Role_OfAPortfolio_IsTheFeatureLevel()
        {
            Assert.That(UnitId.ForPortfolio(4).Role, Is.EqualTo(LevelRole.FeatureLevel));
        }

        [Test]
        public void Role_OfAnUnknownLevel_IsRefusedNamingTheLevelAndHowToNameAUnit()
        {
            var unit = new UnitId(new LevelId(0), 4);

            var refusal = Assert.Throws<InvalidOperationException>(() => _ = unit.Role);

            Assert.That(refusal.Message, Is.EqualTo("The unit 4 names the level '0', but levels are numbered from 1. Name the unit by a level the organization holds."));
        }
    }
}
