using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Tests.Modules.Access.Domain
{
    /// <summary>Two equal rows on one unit, which the database refuses to store. Everything else is shown on stored rows.</summary>
    [TestFixture]
    public class UserWithPermissionsTest
    {
        private static readonly UnitId TeamFive = UnitId.ForTeam(5);

        private UserPermission[] twoEqualRows = null!;

        [SetUp]
        public void SamIsViewerOfTeamFiveTwice() => twoEqualRows = [ViewerOfTeamFive(), ViewerOfTeamFive()];

        [Test]
        public void Being_given_the_role_again_leaves_both_rows_alone()
        {
            var change = Sam().SetRoleOn(TeamFive, UserRole.Viewer, DateTime.UnixEpoch);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(change.RowsToAdd, Is.Empty, "WHAT: a role already held was added. WHY: the person holds it. HOW: add it only when no row gives it.");
                Assert.That(change.RowsToRemove, Is.Empty, "WHAT: a row of the same role goes. WHY: only the other role of the unit makes room. HOW: remove the rows of the other role alone.");
            }
        }

        [Test]
        public void Leaving_the_unit_removes_both_rows()
        {
            var change = Sam().Leave(TeamFive);

            Assert.That(change.RowsToRemove, Is.EquivalentTo(twoEqualRows),
                "WHAT: the person keeps a row on the unit they left. WHY: one row left over still gives them the role. HOW: remove every row that gives a role on the unit.");
        }

        private static UserPermission ViewerOfTeamFive() => new() { UserProfileId = 42, ScopeType = PermissionScopeType.Team, ScopeId = 5, Role = UserRole.Viewer };

        private UserWithPermissions Sam() => new(42, twoEqualRows);
    }
}
