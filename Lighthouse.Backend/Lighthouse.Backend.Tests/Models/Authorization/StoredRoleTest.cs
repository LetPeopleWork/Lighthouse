using System.Reflection;
using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Tests.Models.Authorization
{
    /// <summary>
    /// L8: on a unit the admin role is Admin on every level. It is written with the value the release before reads, Team
    /// Admin on a Team and Portfolio Admin on any upper unit, and every admin role stored on a unit reads back as Admin.
    /// An old admin role on a scope that is not a unit reads as itself and grants nothing, as before. The scope is reached
    /// by its stored form, so a type that does not exist yet is a failed expectation, not a build error.
    /// </summary>
    [TestFixture]
    public class StoredRoleTest
    {
        [TestCase(UserRole.UnitAdmin, PermissionScopeType.Team, 1, 7, UserRole.TeamAdmin, UserRole.UnitAdmin, TestName = "L8 Admin on a Team is written as Team Admin and reads back as Admin")]
        [TestCase(UserRole.UnitAdmin, PermissionScopeType.Portfolio, 2, 5, UserRole.PortfolioAdmin, UserRole.UnitAdmin, TestName = "L8 Admin on a unit on level 2 is written as Portfolio Admin and reads back as Admin")]
        [TestCase(UserRole.UnitAdmin, PermissionScopeType.Portfolio, 3, 6, UserRole.PortfolioAdmin, UserRole.UnitAdmin, TestName = "L8 Admin on a unit on level 3 is written as Portfolio Admin and reads back as Admin")]
        [TestCase(UserRole.Viewer, PermissionScopeType.Team, 1, 7, UserRole.Viewer, UserRole.Viewer, TestName = "L8 Viewer on a Team is written and read as Viewer")]
        [TestCase(UserRole.Viewer, PermissionScopeType.Portfolio, 2, 5, UserRole.Viewer, UserRole.Viewer, TestName = "L8 Viewer on a unit on level 2 is written and read as Viewer")]
        [TestCase(UserRole.Viewer, PermissionScopeType.Portfolio, 3, 6, UserRole.Viewer, UserRole.Viewer, TestName = "L8 Viewer on a unit on level 3 is written and read as Viewer")]
        public void A_role_on_a_unit_is_written_as_the_release_before_reads_it_and_reads_back_as_given(UserRole given, PermissionScopeType kind, int level, int number, UserRole stored, UserRole readBack)
        {
            var scope = PermissionScopeTest.Stored.Read(kind, level, number);

            var written = Call("Write", given, scope);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(written, Is.EqualTo(stored), "WHAT: a role on a unit is stored with another value than the release before reads. WHY: after a rollback the release before must still read every role written since. HOW: write Admin as Team Admin on a Team and as Portfolio Admin on any upper unit, and Viewer as Viewer.");
                Assert.That(Call("Read", written, scope), Is.EqualTo(readBack), "WHAT: a role on a unit does not read back as the role given. WHY: the Access tab offers Viewer and Admin on every level and shows what was given. HOW: read Team Admin and Portfolio Admin on a unit as Admin.");
            }
        }

        [TestCase(UserRole.TeamAdmin, PermissionScopeType.Team, 1, 7, UserRole.UnitAdmin, TestName = "L8 a stored Team Admin on a Team reads as Admin")]
        [TestCase(UserRole.PortfolioAdmin, PermissionScopeType.Portfolio, 2, 5, UserRole.UnitAdmin, TestName = "L8 a stored Portfolio Admin on a unit on level 2 reads as Admin")]
        [TestCase(UserRole.PortfolioAdmin, PermissionScopeType.AllUnits, null, null, UserRole.PortfolioAdmin, TestName = "L8 a stored Portfolio Admin on all units reads as itself")]
        [TestCase(UserRole.TeamAdmin, PermissionScopeType.System, null, null, UserRole.TeamAdmin, TestName = "L8 a stored Team Admin on the organisation reads as itself")]
        public void A_stored_admin_role_reads_as_Admin_only_on_a_unit(UserRole stored, PermissionScopeType kind, int? level, int? number, UserRole expected)
        {
            var scope = PermissionScopeTest.Stored.Read(kind, level, number);

            var read = Call("Read", stored, scope);

            Assert.That(read, Is.EqualTo(expected), "WHAT: a stored admin role reads as another role than expected. WHY: an old admin role is Admin of the unit it names, and on a scope that is not a unit it must keep granting nothing rather than become Admin of every unit. HOW: map Team Admin and Portfolio Admin to Admin only on a unit scope.");
        }

        private static UserRole Call(string method, UserRole role, object scope)
        {
            var storedRole = typeof(UserRole).Assembly.GetType("Lighthouse.Backend.Models.Authorization.StoredRole");
            var found = storedRole?.GetMethod(method, BindingFlags.Public | BindingFlags.Static, [typeof(UserRole), typeof(UserRole).Assembly.GetType("Lighthouse.Backend.Models.Authorization.PermissionScope") ?? scope.GetType()]);
            Assert.That(found, Is.Not.Null, $"WHAT: there is no StoredRole.{method}(role, scope). WHY: one reader and one writer decide how a role on a unit is stored, so no reader decides it by kind on its own. HOW: add StoredRole.Read and StoredRole.Write taking a role and a PermissionScope.");
            return (UserRole)found!.Invoke(null, [role, scope])!;
        }
    }
}
