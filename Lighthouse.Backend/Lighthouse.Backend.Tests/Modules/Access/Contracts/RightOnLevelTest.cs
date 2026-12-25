using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;

namespace Lighthouse.Backend.Tests.Modules.Access.Contracts
{
    /// <summary>Each table names every right there is, so a right added later fails here until its form on the level is written down.</summary>
    [TestFixture]
    public class RightOnLevelTest
    {
        [Test]
        public void On_the_leaf_level_a_right_counts_as_written_and_a_right_of_an_upper_unit_counts_nowhere()
        {
            Assert.That(EveryRightOn(1), Is.EquivalentTo(new Dictionary<RbacGuardRequirement, RbacGuardRequirement?>
            {
                [RbacGuardRequirement.SystemAdmin] = RbacGuardRequirement.SystemAdmin,
                [RbacGuardRequirement.TeamRead] = RbacGuardRequirement.TeamRead,
                [RbacGuardRequirement.TeamWrite] = RbacGuardRequirement.TeamWrite,
                [RbacGuardRequirement.PortfolioRead] = null,
                [RbacGuardRequirement.PortfolioWrite] = null,
                [RbacGuardRequirement.CanCreateTeam] = RbacGuardRequirement.CanCreateTeam,
                [RbacGuardRequirement.CanCreatePortfolio] = null,
                [RbacGuardRequirement.CanDeleteUnit] = RbacGuardRequirement.CanDeleteUnit,
                [RbacGuardRequirement.SystemAdminOrBootstrap] = RbacGuardRequirement.SystemAdminOrBootstrap,
                [RbacGuardRequirement.AnyScopedAdmin] = RbacGuardRequirement.AnyScopedAdmin,
                [RbacGuardRequirement.TeamContribute] = RbacGuardRequirement.TeamContribute,
            }));
        }

        [TestCase(2)]
        [TestCase(3)]
        public void On_every_level_above_a_right_counts_in_its_upper_unit_form_and_a_right_without_one_counts_nowhere(int level)
        {
            Assert.That(EveryRightOn(level), Is.EquivalentTo(new Dictionary<RbacGuardRequirement, RbacGuardRequirement?>
            {
                [RbacGuardRequirement.SystemAdmin] = RbacGuardRequirement.SystemAdmin,
                [RbacGuardRequirement.TeamRead] = RbacGuardRequirement.PortfolioRead,
                [RbacGuardRequirement.TeamWrite] = RbacGuardRequirement.PortfolioWrite,
                [RbacGuardRequirement.PortfolioRead] = null,
                [RbacGuardRequirement.PortfolioWrite] = null,
                [RbacGuardRequirement.CanCreateTeam] = RbacGuardRequirement.CanCreatePortfolio,
                [RbacGuardRequirement.CanCreatePortfolio] = null,
                [RbacGuardRequirement.CanDeleteUnit] = RbacGuardRequirement.CanDeleteUnit,
                [RbacGuardRequirement.SystemAdminOrBootstrap] = RbacGuardRequirement.SystemAdminOrBootstrap,
                [RbacGuardRequirement.AnyScopedAdmin] = RbacGuardRequirement.AnyScopedAdmin,
                [RbacGuardRequirement.TeamContribute] = null,
            }));
        }

        [Test]
        public void On_a_number_that_names_no_level_no_right_counts()
        {
            Assert.That(EveryRightOn(0).Values, Is.All.Null);
        }

        private static Dictionary<RbacGuardRequirement, RbacGuardRequirement?> EveryRightOn(int level)
        {
            return Enum.GetValues<RbacGuardRequirement>()
                .ToDictionary(right => right, right => RightOnLevel.For(LevelId.FromNumber(level), right));
        }
    }
}
