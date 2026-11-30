using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Tests.Modules.Access.Domain
{
    /// <summary>Which rows and rules make a person administer a unit: a System row never does, a Viewer rule never does, an admin rule on all units does on every level.</summary>
    [TestFixture]
    public class EffectiveAccessAdministersTest
    {
        [Test]
        public void A_System_Admin_row_alone_administers_no_unit()
        {
            var access = EffectiveAccess.Resolve([new PermissionRule(PermissionScopeType.System, null, UserRole.SystemAdmin)], []);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(access.AdministersAnyUnit, Is.False, "WHAT: the System row counted as a unit role. WHY: a System row names no unit. HOW: take only Team and Portfolio rows with a number as unit rows.");
                Assert.That(access.IsSystemAdmin, Is.True, "WHAT: the System row was lost. WHY: it gives the System role. HOW: resolve the System role from the System row.");
            }
        }

        [Test]
        public void A_Viewer_rule_administers_no_unit()
        {
            var access = EffectiveAccess.Resolve([], [new PermissionRule(PermissionScopeType.AllUnits, null, UserRole.Viewer)]);

            Assert.That(access.AdministersAnyUnit, Is.False, "WHAT: a Viewer rule counted as administering. WHY: Viewer is no admin role on any level. HOW: a reach administers only where it gives that level's admin role.");
        }

        [Test]
        public void An_admin_rule_on_all_units_writes_every_Team_and_Portfolio()
        {
            var access = EffectiveAccess.Resolve([], [new PermissionRule(PermissionScopeType.AllUnits, null, UserRole.UnitAdmin)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(access.CanWrite(UnitId.ForTeam(1)), Is.True, "WHAT: an admin rule on all units does not write a Team. WHY: it reads as Team Admin on a Team. HOW: translate the admin rule to the unit's admin role.");
                Assert.That(access.CanWrite(UnitId.ForPortfolio(7)), Is.True, "WHAT: an admin rule on all units does not write a Portfolio. WHY: it reads as Portfolio Admin on a Portfolio. HOW: as above.");
                Assert.That(access.AdministersAnyUnit, Is.True, "WHAT: an admin rule on all units administers nothing. WHY: it administers every unit. HOW: as above.");
            }
        }
    }
}
