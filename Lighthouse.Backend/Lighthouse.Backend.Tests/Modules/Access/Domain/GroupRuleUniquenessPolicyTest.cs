using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Tests.Modules.Access.Domain
{
    /// <summary>Which rules stand beside the one a group has. Equal rules are shown where rules are added and changed.</summary>
    [TestFixture]
    public class GroupRuleUniquenessPolicyTest
    {
        [TestCase(2, UserRole.Viewer, TestName = "A group that views a Team can view the level 2 unit with the same number")]
        [TestCase(3, UserRole.Viewer, TestName = "A group that views a Team can view the level 3 unit with the same number")]
        [TestCase(1, UserRole.UnitAdmin, TestName = "A group that views a Team can administer it as well")]
        public void Adding_a_rule_beside_Viewer_on_Team_5(int level, UserRole role)
        {
            var uniqueness = new GroupRuleUniquenessPolicy([new PermissionRule(PermissionScope.On(UnitId.ForTeam(5)), UserRole.Viewer)]);

            var adding = uniqueness.Adding(new PermissionRule(PermissionScope.On(new UnitId(LevelId.FromNumber(level), 5)), role));

            Assert.That(adding.Succeeded, Is.True,
                "WHAT: a different rule was refused as a duplicate. WHY: units on different levels may have the same number, and one group may hold two roles on one unit. HOW: compare the unit's level, its number and the role together.");
        }
    }
}
