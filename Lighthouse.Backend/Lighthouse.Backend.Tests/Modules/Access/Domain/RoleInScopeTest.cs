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

        private static readonly PermissionScopeType[] EveryScope = [.. Enum.GetValues<PermissionScopeType>(), (PermissionScopeType)99];

        private static readonly int?[] WithAndWithoutANumber = [null, 5];

        private static readonly UnitId[] ATeamAndAPortfolio = [UnitId.ForTeam(5), UnitId.ForPortfolio(5)];

        [Test]
        public void A_member_holds_Viewer_or_the_admin_role_of_their_one_unit()
        {
            var fitting =
                from unit in ATeamAndAPortfolio
                from role in EveryRole
                let given = RoleInScope.TryForMember(unit, role, out var roleInScope) ? roleInScope : null
                where given is not null
                select $"{role} on {unit.Level} takes {given.RequiredToGive}";

            string[] expected =
            [
                "TeamAdmin on Team takes TeamWrite",
                "Viewer on Team takes TeamRead",
                "PortfolioAdmin on Portfolio takes PortfolioWrite",
                "Viewer on Portfolio takes PortfolioRead",
            ];
            Assert.That(fitting, Is.EquivalentTo(expected),
                "WHAT: a member may hold another role, or giving one asks something else. WHY: a member holds a role on one unit, and only whoever has that right there may give it. HOW: let a unit take Viewer and its own admin role alone.");
        }

        [Test]
        public void A_group_rule_gives_a_role_on_the_organisation_on_all_units_or_on_one_unit()
        {
            string[] expected =
            [
                "SystemAdmin on System takes SystemAdmin",
                "TeamAdmin on Team 5 takes TeamWrite",
                "Viewer on Team 5 takes TeamRead",
                "PortfolioAdmin on Portfolio 5 takes PortfolioWrite",
                "Viewer on Portfolio 5 takes PortfolioRead",
                "Viewer on AllUnits takes SystemAdmin",
                "UnitAdmin on AllUnits takes SystemAdmin",
            ];
            Assert.That(Fitting(rule => RoleInScope.TryForGroupRule(rule, out var roleInScope) ? roleInScope : null), Is.EquivalentTo(expected),
                "WHAT: a group rule may give another role, or giving one asks something else. WHY: a rule names a number only for one unit, and a role reaching every unit is for a System Admin to give. HOW: take the organisation and all units without a number, a unit with one.");
        }

        [Test]
        public void An_API_key_entry_gives_a_role_on_the_organisation_or_on_one_unit_and_never_on_all_units()
        {
            string[] expected =
            [
                "SystemAdmin on System takes SystemAdmin",
                "SystemAdmin on System 5 takes SystemAdmin",
                "TeamAdmin on Team 5 takes TeamWrite",
                "Viewer on Team 5 takes TeamRead",
                "PortfolioAdmin on Portfolio 5 takes PortfolioWrite",
                "Viewer on Portfolio 5 takes PortfolioRead",
            ];
            Assert.That(Fitting(entry => RoleInScope.TryForApiKeyEntry(entry, out var roleInScope) ? roleInScope : null), Is.EquivalentTo(expected),
                "WHAT: a key entry may give another role, or giving one asks something else. WHY: a key on all units would reach every Team and Portfolio. HOW: take the organisation and one unit alone.");
        }

        [Test]
        public void Only_the_System_scope_is_the_organisation()
        {
            Assert.That(EveryScope.Where(RoleInScope.IsTheOrganisation), Is.EqualTo([PermissionScopeType.System]),
                "WHAT: another scope counts as the organisation, or System does not. WHY: the rows of a deleted unit are removed for every scope except the organisation, whose rows are the System Admins. HOW: answer true for System alone.");
        }

        private static IEnumerable<string> Fitting(Func<PermissionRule, RoleInScope?> ask)
            => from scope in EveryScope
               from number in WithAndWithoutANumber
               from role in EveryRole
               let given = ask(new PermissionRule(scope, number, role))
               where given is not null
               select $"{role} on {scope}{(number is null ? "" : $" {number}")} takes {given.RequiredToGive}";
    }
}
