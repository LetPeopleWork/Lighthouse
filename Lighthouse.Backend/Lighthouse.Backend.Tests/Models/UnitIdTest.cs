using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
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
            var unit = new UnitId("Programme", 4);

            var refusal = Assert.Throws<InvalidOperationException>(() => _ = unit.Role);

            Assert.That(refusal.Message, Is.EqualTo("The unit 4 names the level 'Programme', which is neither 'Team' nor 'Portfolio'. Name the unit with UnitId.ForTeam or UnitId.ForPortfolio."));
        }
    }
}
