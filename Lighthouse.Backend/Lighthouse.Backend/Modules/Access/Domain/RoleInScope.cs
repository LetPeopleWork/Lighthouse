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

        public static bool IsTheOrganisation(PermissionScopeType scopeType) => scopeType == PermissionScopeType.System;

        public static bool TryForMember(UnitId unit, UserRole role, [NotNullWhen(true)] out RoleInScope? roleInScope)
        {
            roleInScope = OnUnit(unit, role);
            return roleInScope is not null;
        }

        public static bool TryForGroupRule(PermissionRule rule, [NotNullWhen(true)] out RoleInScope? roleInScope)
        {
            var onTheOrganisation = rule.ScopeId is null ? OnTheOrganisation(rule) : null;
            roleInScope = onTheOrganisation ?? OnAllUnits(rule) ?? OnItsUnit(rule);
            return roleInScope is not null;
        }

        /// <summary>
        /// A System Admin entry that names a unit number fits, and the number must stay on it: a stored entry with a
        /// number grants nothing, so taking the number away would turn a key without rights into a System Admin key.
        /// </summary>
        public static bool TryForApiKeyEntry(PermissionRule entry, [NotNullWhen(true)] out RoleInScope? roleInScope)
        {
            roleInScope = OnTheOrganisation(entry) ?? OnItsUnit(entry);
            return roleInScope is not null;
        }

        private static RoleInScope? OnTheOrganisation(PermissionRule rule)
        {
            return IsTheOrganisation(rule.ScopeType) && rule.Role == UserRole.SystemAdmin ? new RoleInScope(rule.Role, null) : null;
        }

        private static RoleInScope? OnAllUnits(PermissionRule rule)
        {
            return AppliesTo.TryFrom(rule, out _) ? new RoleInScope(rule.Role, null) : null;
        }

        private static RoleInScope? OnItsUnit(PermissionRule rule)
        {
            return rule is { ScopeType: PermissionScopeType.Team or PermissionScopeType.Portfolio, ScopeId: { } unitId }
                ? OnUnit(StoredUnitKind.UnitOf(rule.ScopeType, unitId), rule.Role)
                : null;
        }

        private static RoleInScope? OnUnit(UnitId unit, UserRole role)
        {
            return role == UserRole.Viewer || role == AdminRoleOn(unit) ? new RoleInScope(role, unit) : null;
        }

        private static UserRole AdminRoleOn(UnitId unit)
        {
            return unit.Role == LevelRole.Leaf ? UserRole.TeamAdmin : UserRole.PortfolioAdmin;
        }
    }
}
