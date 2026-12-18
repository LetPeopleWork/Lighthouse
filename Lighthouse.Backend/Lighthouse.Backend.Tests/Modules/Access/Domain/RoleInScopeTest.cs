using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Tests.Modules.Access.Domain
{
    /// <summary>Which role fits where for each of those who hold one, and what giving it asks of the giver.</summary>
    [TestFixture]
    public class RoleInScopeTest
    {
        private static readonly UserRole[] EveryRole = [.. Enum.GetValues<UserRole>(), (UserRole)99];

        private static readonly UnitId Team5 = UnitId.ForTeam(5);

        private static readonly UnitId Level2Unit5 = UnitId.ForPortfolio(5);

        private static readonly UnitId Level3Unit5 = new(LevelId.FromNumber(3), 5);

        private static readonly UnitId[] AUnitOnEachLevel = [Team5, Level2Unit5, Level3Unit5];

        private static readonly (string Name, PermissionScope Scope)[] EveryScope =
        [
            ("the organisation", PermissionScope.TheOrganisation),
            ("all units", PermissionScope.AllUnits),
            ("level 1 unit 5", PermissionScope.On(Team5)),
            ("level 2 unit 5", PermissionScope.On(Level2Unit5)),
            ("level 3 unit 5", PermissionScope.On(Level3Unit5)),
            ("an unreadable scope", PermissionScope.Unreadable),
        ];

        [Test]
        public void A_member_holds_Viewer_or_Admin_of_their_one_unit_on_every_level()
        {
            var fitting =
                from unit in AUnitOnEachLevel
                from role in EveryRole
                let given = RoleInScope.TryForMember(unit, role, out var roleInScope) ? roleInScope : null
                where given is not null
                select $"{role} on level {unit.Level.ToNumber()} takes {given.RequiredToGive}";

            string[] expected =
            [
                "UnitAdmin on level 1 takes TeamWrite",
                "Viewer on level 1 takes TeamRead",
                "UnitAdmin on level 2 takes PortfolioWrite",
                "Viewer on level 2 takes PortfolioRead",
                "UnitAdmin on level 3 takes PortfolioWrite",
                "Viewer on level 3 takes PortfolioRead",
            ];
            Assert.That(fitting, Is.EquivalentTo(expected),
                "WHAT: a member may hold another role, or giving one asks something else. WHY: a member holds Viewer or Admin on one unit of any level, and only whoever has that right there may give it. HOW: let a unit take Viewer and UnitAdmin alone.");
        }

        [Test]
        public void A_group_rule_gives_a_role_on_the_organisation_on_all_units_or_on_one_unit()
        {
            string[] expected =
            [
                "SystemAdmin on the organisation takes SystemAdmin",
                "Viewer on all units takes SystemAdmin",
                "UnitAdmin on all units takes SystemAdmin",
                "UnitAdmin on level 1 unit 5 takes TeamWrite",
                "Viewer on level 1 unit 5 takes TeamRead",
                "UnitAdmin on level 2 unit 5 takes PortfolioWrite",
                "Viewer on level 2 unit 5 takes PortfolioRead",
                "UnitAdmin on level 3 unit 5 takes PortfolioWrite",
                "Viewer on level 3 unit 5 takes PortfolioRead",
            ];
            Assert.That(Fitting(rule => RoleInScope.TryForGroupRule(rule, out var roleInScope) ? roleInScope : null), Is.EquivalentTo(expected),
                "WHAT: a group rule may give another role, or giving one asks something else. WHY: a role reaching every unit is for a System Admin to give, and a rule on one unit gives Viewer or Admin there. HOW: take the organisation, all units and one unit, and nothing unreadable.");
        }

        [Test]
        public void An_API_key_entry_gives_a_role_on_the_organisation_or_on_one_unit_and_never_on_all_units()
        {
            string[] expected =
            [
                "SystemAdmin on the organisation takes SystemAdmin",
                "UnitAdmin on level 1 unit 5 takes TeamWrite",
                "Viewer on level 1 unit 5 takes TeamRead",
                "UnitAdmin on level 2 unit 5 takes PortfolioWrite",
                "Viewer on level 2 unit 5 takes PortfolioRead",
                "UnitAdmin on level 3 unit 5 takes PortfolioWrite",
                "Viewer on level 3 unit 5 takes PortfolioRead",
            ];
            Assert.That(Fitting(entry => RoleInScope.TryForApiKeyEntry(entry, out var roleInScope) ? roleInScope : null), Is.EquivalentTo(expected),
                "WHAT: a key entry may give another role, or giving one asks something else. WHY: a key on all units would reach every unit. HOW: take the organisation and one unit alone.");
        }

        [TestCase(PermissionScopeType.System, null, 5, UserRole.SystemAdmin, TestName = "A numbered System row gives no role")]
        [TestCase(PermissionScopeType.Team, 2, 5, UserRole.TeamAdmin, TestName = "An old Team Admin on an upper unit gives no role")]
        [TestCase(PermissionScopeType.Portfolio, 1, 5, UserRole.PortfolioAdmin, TestName = "An old Portfolio Admin on a leaf unit gives no role")]
        [TestCase(PermissionScopeType.Team, null, 5, UserRole.Viewer, TestName = "A unit row without its level gives no role")]
        public void A_stored_row_that_names_no_fitting_role_gives_none(PermissionScopeType kind, int? level, int? number, UserRole role)
        {
            var row = PermissionRule.FromStored(kind, level, number, role);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RoleInScope.TryForGroupRule(row, out _), Is.False, $"WHAT: the stored {role} on {kind} level {level} number {number} fits a group rule. WHY: a row that names no unit, or an old admin role of the other kind of unit, grants nothing, as before. HOW: read the row through PermissionRule.FromStored and admit only Viewer and UnitAdmin on a unit.");
                Assert.That(RoleInScope.TryForApiKeyEntry(row, out _), Is.False, $"WHAT: the stored {role} on {kind} level {level} number {number} fits a key entry. WHY: as above. HOW: as above.");
            }
        }

        [TestCase(PermissionScopeType.Team, 1, UserRole.TeamAdmin, TestName = "An old Team Admin on a leaf unit reads as Admin")]
        [TestCase(PermissionScopeType.Portfolio, 2, UserRole.PortfolioAdmin, TestName = "An old Portfolio Admin on a level 2 unit reads as Admin")]
        [TestCase(PermissionScopeType.Portfolio, 3, UserRole.PortfolioAdmin, TestName = "An old Portfolio Admin on a level 3 unit reads as Admin")]
        public void A_stored_admin_row_of_its_own_kind_of_unit_gives_Admin_on_that_unit(PermissionScopeType kind, int level, UserRole role)
        {
            var row = PermissionRule.FromStored(kind, level, 5, role);

            Assert.That(RoleInScope.TryForApiKeyEntry(row, out var given) ? given.RequiredToGive : (RbacGuardRequirement?)null,
                Is.EqualTo(level == 1 ? RbacGuardRequirement.TeamWrite : RbacGuardRequirement.PortfolioWrite),
                $"WHAT: a stored {role} on level {level} unit 5 does not read as Admin of that unit. WHY: rows stored before name the unit's admin role by its kind. HOW: read the role through StoredRole.Read.");
        }

        [Test]
        public void Only_the_System_scope_is_the_organisation()
        {
            PermissionScopeType[] everyStoredScope = [.. Enum.GetValues<PermissionScopeType>(), (PermissionScopeType)99];

            Assert.That(everyStoredScope.Where(RoleInScope.IsTheOrganisation), Is.EqualTo([PermissionScopeType.System]),
                "WHAT: another scope counts as the organisation, or System does not. WHY: the rows of a deleted unit are removed for every scope except the organisation, whose rows are the System Admins. HOW: answer true for System alone.");
        }

        private static IEnumerable<string> Fitting(Func<PermissionRule, RoleInScope?> ask)
            => from scope in EveryScope
               from role in EveryRole
               let given = ask(new PermissionRule(scope.Scope, role))
               where given is not null
               select $"{role} on {scope.Name} takes {given.RequiredToGive}";
    }
}
