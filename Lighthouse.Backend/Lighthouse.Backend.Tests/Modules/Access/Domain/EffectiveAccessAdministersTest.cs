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
            var access = EffectiveAccess.Resolve([new PermissionRule(PermissionScope.TheOrganisation, UserRole.SystemAdmin)], []);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(access.AdministersAnyUnit, Is.False, "WHAT: the System row counted as a unit role. WHY: a System row names no unit. HOW: take only rows on one unit as unit rows.");
                Assert.That(access.IsSystemAdmin, Is.True, "WHAT: the System row was lost. WHY: it gives the System role. HOW: resolve the System role from the System row.");
            }
        }

        [Test]
        public void A_Viewer_rule_administers_no_unit()
        {
            var access = EffectiveAccess.Resolve([], [new PermissionRule(PermissionScope.AllUnits, UserRole.Viewer)]);

            Assert.That(access.AdministersAnyUnit, Is.False, "WHAT: a Viewer rule counted as administering. WHY: Viewer is no admin role on any level. HOW: a reach administers only where it gives Admin.");
        }

        [Test]
        public void An_admin_rule_on_all_units_writes_a_unit_on_every_level()
        {
            var access = EffectiveAccess.Resolve([], [new PermissionRule(PermissionScope.AllUnits, UserRole.UnitAdmin)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(access.CanWrite(UnitId.ForTeam(1)), Is.True, "WHAT: an admin rule on all units does not write a Team. WHY: Admin on all units is Admin on every unit. HOW: let a rule on all units reach every unit.");
                Assert.That(access.CanWrite(UnitId.ForPortfolio(7)), Is.True, "WHAT: an admin rule on all units does not write a Portfolio. WHY: Admin on all units is Admin on every unit. HOW: as above.");
                Assert.That(access.CanWrite(new UnitId(LevelId.FromNumber(3), 8)), Is.True, "WHAT: an admin rule on all units does not write a level-3 unit. WHY: Admin on all units is Admin on every unit, whatever its level. HOW: as above.");
                Assert.That(access.AdministersAnyUnit, Is.True, "WHAT: an admin rule on all units administers nothing. WHY: it administers every unit. HOW: as above.");
            }
        }
    }
}
