using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Domain
{
    [TestFixture]
    public class UnitTypeLossNoticeTest
    {
        [Test]
        [TestCase("Team", 1)]
        [TestCase("Portfolio", 2)]
        [TestCase("Something else", null)]
        [TestCase("", null)]
        public void A_notice_says_the_level_of_its_stored_kind(string storedKind, int? expectedLevel)
        {
            var notice = new UnitTypeLossNotice { StoredKind = storedKind };

            Assert.That(notice.LevelId, Is.EqualTo(expectedLevel));
        }
    }
}
