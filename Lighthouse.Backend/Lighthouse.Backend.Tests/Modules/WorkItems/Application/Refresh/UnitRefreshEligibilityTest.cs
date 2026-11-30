using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application.Refresh
{
    public class UnitRefreshEligibilityTest
    {
        private static readonly UnitView ATeam = new(UnitId.ForTeam(7), "Payments", 1);

        [TestCase(LevelRole.Leaf, 3)]
        [TestCase(LevelRole.FeatureLevel, 1)]
        public void For_WithoutPremium_LevelAtTheFreeTierLimit_Refreshes(LevelRole role, int unitCountOnLevel)
        {
            var eligibility = UnitRefreshEligibility.For(ATeam, role, premium: false, unitCountOnLevel);

            Assert.That(eligibility, Is.EqualTo(new RefreshEligibility.Refresh()));
        }

        [TestCase(LevelRole.Leaf, 4)]
        [TestCase(LevelRole.FeatureLevel, 2)]
        public void For_WithoutPremium_LevelOneUnitOverTheFreeTierLimit_IsSkippedForTheFreeTier(LevelRole role, int unitCountOnLevel)
        {
            var eligibility = UnitRefreshEligibility.For(ATeam, role, premium: false, unitCountOnLevel);

            Assert.That(eligibility, Is.EqualTo(new RefreshEligibility.Skip(SkipReason.FreeTierExceeded)));
        }

        [TestCase(LevelRole.Leaf)]
        [TestCase(LevelRole.FeatureLevel)]
        public void For_WithPremium_LevelOverTheFreeTierLimit_Refreshes(LevelRole role)
        {
            var eligibility = UnitRefreshEligibility.For(ATeam, role, premium: true, unitCountOnLevel: 12);

            Assert.That(eligibility, Is.EqualTo(new RefreshEligibility.Refresh()));
        }

        [Test]
        public void For_UnitThatNeedsItemTypes_IsSkippedForItsItemTypesEvenWhenTheLevelIsOverTheFreeTier()
        {
            var eligibility = UnitRefreshEligibility.For(ATeam, LevelRole.Leaf, premium: false, unitCountOnLevel: 9, needsItemTypes: true);

            Assert.That(eligibility, Is.EqualTo(new RefreshEligibility.Skip(SkipReason.NeedsItemTypes)));
        }

        [Test]
        public void For_UnitThatNeedsItemTypes_WithPremium_IsSkippedForItsItemTypes()
        {
            var eligibility = UnitRefreshEligibility.For(ATeam, LevelRole.Leaf, premium: true, unitCountOnLevel: 1, needsItemTypes: true);

            Assert.That(eligibility, Is.EqualTo(new RefreshEligibility.Skip(SkipReason.NeedsItemTypes)));
        }

        [Test]
        public void For_NoUnit_IsRefusedNamingTheUnit()
        {
            var refusal = Assert.Throws<ArgumentNullException>(() => UnitRefreshEligibility.For(null!, LevelRole.Leaf, premium: true, unitCountOnLevel: 1));

            Assert.That(refusal.ParamName, Is.EqualTo("unit"));
        }

        [Test]
        public void For_WithoutPremium_LevelThatIsNeitherLeafNorFeatureLevel_IsRefused()
        {
            var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => UnitRefreshEligibility.For(ATeam, (LevelRole)99, premium: false, unitCountOnLevel: 1));

            Assert.That(refusal.Message, Does.StartWith("The level role 99 has no free-tier limit. Ask for Leaf or FeatureLevel."));
        }
    }
}
