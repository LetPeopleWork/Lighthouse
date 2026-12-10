using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Tests.Modules.Access.Domain
{
    /// <summary>Which rules stand beside the one a group has. Equal rules are shown where rules are added and changed.</summary>
    [TestFixture]
    public class GroupRuleUniquenessPolicyTest
    {
        [TestCase(PermissionScopeType.Portfolio, UserRole.Viewer, TestName = "A group that views a Team can view the Portfolio with the same number")]
        [TestCase(PermissionScopeType.Team, UserRole.TeamAdmin, TestName = "A group that views a Team can administer it as well")]
        public void Adding_a_rule_beside_Viewer_on_Team_5(PermissionScopeType scopeType, UserRole role)
        {
            var uniqueness = new GroupRuleUniquenessPolicy([new PermissionRule(PermissionScopeType.Team, 5, UserRole.Viewer)]);

            var adding = uniqueness.Adding(new PermissionRule(scopeType, 5, role));

            Assert.That(adding.Succeeded, Is.True,
                "WHAT: a different rule was refused as a duplicate. WHY: a Team and a Portfolio may have the same number, and one group may hold two roles on one unit. HOW: compare the kind of scope, its number and the role together.");
        }
    }
}
