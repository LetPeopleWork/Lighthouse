using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application.Refresh
{
    public class UnitRefreshEligibilityTest
    {
        private static readonly UnitView ATeam = new(UnitId.ForTeam(7), "Payments", 1);

        [TestCase(1, 3)]
        [TestCase(2, 1)]
        public void For_WithoutPremium_LevelAtTheFreeTierLimit_Refreshes(int place, int unitCountOnLevel)
        {
            var eligibility = UnitRefreshEligibility.For(ATeam, LevelPosition.At(place), premium: false, unitCountOnLevel);

            Assert.That(eligibility, Is.EqualTo(new RefreshEligibility.Refresh()));
        }

        [TestCase(1, 4)]
        [TestCase(2, 2)]
        [TestCase(3, 1)]
        public void For_WithoutPremium_LevelOneUnitOverTheFreeTierLimit_IsSkippedForTheFreeTier(int place, int unitCountOnLevel)
        {
            var eligibility = UnitRefreshEligibility.For(ATeam, LevelPosition.At(place), premium: false, unitCountOnLevel);

            Assert.That(eligibility, Is.EqualTo(new RefreshEligibility.Skip(SkipReason.FreeTierExceeded)));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void For_WithPremium_LevelOverTheFreeTierLimit_Refreshes(int place)
        {
            var eligibility = UnitRefreshEligibility.For(ATeam, LevelPosition.At(place), premium: true, unitCountOnLevel: 12);

            Assert.That(eligibility, Is.EqualTo(new RefreshEligibility.Refresh()));
        }

        [Test]
        public void For_UnitThatNeedsItemTypes_IsSkippedForItsItemTypesEvenWhenTheLevelIsOverTheFreeTier()
        {
            var eligibility = UnitRefreshEligibility.For(ATeam, LevelPosition.Leaf, premium: false, unitCountOnLevel: 9, needsItemTypes: true);

            Assert.That(eligibility, Is.EqualTo(new RefreshEligibility.Skip(SkipReason.NeedsItemTypes)));
        }

        [Test]
        public void For_UnitThatNeedsItemTypes_WithPremium_IsSkippedForItsItemTypes()
        {
            var eligibility = UnitRefreshEligibility.For(ATeam, LevelPosition.Leaf, premium: true, unitCountOnLevel: 1, needsItemTypes: true);

            Assert.That(eligibility, Is.EqualTo(new RefreshEligibility.Skip(SkipReason.NeedsItemTypes)));
        }

        [Test]
        public void For_NoUnit_IsRefusedNamingTheUnit()
        {
            var refusal = Assert.Throws<ArgumentNullException>(() => UnitRefreshEligibility.For(null!, LevelPosition.Leaf, premium: true, unitCountOnLevel: 1));

            Assert.That(refusal.ParamName, Is.EqualTo("unit"));
        }
    }
}
