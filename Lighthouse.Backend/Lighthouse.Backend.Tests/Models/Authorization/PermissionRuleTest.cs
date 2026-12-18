using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Tests.Models.Authorization
{
    /// <summary>
    /// Two rows share a scope when they name the same unit, on its own level, whatever role each gives. A role granted to a
    /// person directly replaces their groups' roles on exactly that scope and no other.
    /// </summary>
    [TestFixture]
    public class PermissionRuleTest
    {
        private static readonly PermissionRule ViewerOnTeam5 = new(PermissionScope.On(UnitId.ForTeam(5)), UserRole.Viewer);

        [TestCase(1, 5, UserRole.UnitAdmin, true, TestName = "Another_role_on_the_same_Team_shares_the_scope")]
        [TestCase(1, 6, UserRole.Viewer, false, TestName = "The_same_role_on_another_Team_does_not_share_the_scope")]
        [TestCase(2, 5, UserRole.Viewer, false, TestName = "A_level_2_unit_with_the_same_number_does_not_share_the_scope")]
        [TestCase(3, 5, UserRole.Viewer, false, TestName = "A_level_3_unit_with_the_same_number_does_not_share_the_scope")]
        public void Rows_share_a_scope_only_on_the_same_unit_of_the_same_level(int level, int number, UserRole role, bool shared)
        {
            var other = new PermissionRule(PermissionScope.On(new UnitId(LevelId.FromNumber(level), number)), role);

            Assert.That(ViewerOnTeam5.HasSameScopeAs(other), Is.EqualTo(shared), $"WHAT: Viewer on Team 5 and {role} on level {level} unit {number} {(shared ? "do not share" : "share")} a scope. WHY: a direct role replaces group roles on the same scope only, so a wrong answer drops or keeps another unit's role. HOW: compare the unit's level and its number.");
        }
    }
}
