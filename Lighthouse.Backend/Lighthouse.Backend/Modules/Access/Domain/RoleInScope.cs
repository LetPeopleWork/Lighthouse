using System.Diagnostics.CodeAnalysis;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>
    /// A role together with a place it fits: the organisation, all units, or one unit. Each of those who hold a role may
    /// hold it in other places, so there is one question for each, and an answer exists only where the role fits.
    /// </summary>
    public sealed class RoleInScope
    {
        private readonly UserRole role;
        private readonly UnitId? unit;

        private RoleInScope(UserRole role, UnitId? unit)
        {
            this.role = role;
            this.unit = unit;
        }

        /// <summary>What a caller must be allowed to do themselves to give this role to another.</summary>
        public RbacGuardRequirement RequiredToGive => (unit?.Role, role) switch
        {
            (null, _) => RbacGuardRequirement.SystemAdmin,
            (LevelRole.Leaf, UserRole.Viewer) => RbacGuardRequirement.TeamRead,
            (LevelRole.Leaf, _) => RbacGuardRequirement.TeamWrite,
            (_, UserRole.Viewer) => RbacGuardRequirement.PortfolioRead,
            _ => RbacGuardRequirement.PortfolioWrite,
        };

        /// <summary>The number of the unit the role is on, empty for the organisation and for all units.</summary>
        public int? UnitNumber => unit?.Number;

        public static bool IsTheOrganisation(PermissionScopeType scopeType) => scopeType == PermissionScopeType.System;

        public static bool TryForMember(UnitId unit, UserRole role, [NotNullWhen(true)] out RoleInScope? roleInScope)
        {
            roleInScope = OnUnit(unit, role);
            return roleInScope is not null;
        }

        public static bool TryForGroupRule(PermissionRule rule, [NotNullWhen(true)] out RoleInScope? roleInScope)
        {
            roleInScope = OnTheOrganisation(rule) ?? OnAllUnits(rule) ?? OnItsUnit(rule);
            return roleInScope is not null;
        }

        /// <summary>A key entry gives a role on the organisation or on one unit, never on all units.</summary>
        public static bool TryForApiKeyEntry(PermissionRule entry, [NotNullWhen(true)] out RoleInScope? roleInScope)
        {
            roleInScope = OnTheOrganisation(entry) ?? OnItsUnit(entry);
            return roleInScope is not null;
        }

        private static RoleInScope? OnTheOrganisation(PermissionRule rule)
        {
            return rule.Scope == PermissionScope.TheOrganisation && rule.Role == UserRole.SystemAdmin ? new RoleInScope(rule.Role, null) : null;
        }

        private static RoleInScope? OnAllUnits(PermissionRule rule)
        {
            return AppliesTo.TryFrom(rule, out _) ? new RoleInScope(rule.Role, null) : null;
        }

        private static RoleInScope? OnItsUnit(PermissionRule rule)
        {
            return rule.Scope is PermissionScope.OnUnit { Unit: var unit } ? OnUnit(unit, rule.Role) : null;
        }

        // On a unit of any level the roles are Viewer and Admin.
        private static RoleInScope? OnUnit(UnitId unit, UserRole role)
        {
            return role is UserRole.Viewer or UserRole.UnitAdmin ? new RoleInScope(role, unit) : null;
        }
    }
}
