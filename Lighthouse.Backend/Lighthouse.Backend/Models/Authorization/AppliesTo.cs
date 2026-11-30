using System.Diagnostics.CodeAnalysis;

namespace Lighthouse.Backend.Models.Authorization
{
    /// <summary>
    /// The part of an SSO group rule that says which units it covers. It names no unit, so a Team or Portfolio created
    /// after the rule is covered with no further grant.
    /// </summary>
    public sealed class AppliesTo
    {
        private readonly PermissionScopeType storedScope;

        private AppliesTo(PermissionScopeType storedScope)
        {
            this.storedScope = storedScope;
        }

        public static AppliesTo AllUnits { get; } = new(PermissionScopeType.AllUnits);

        /// <summary>
        /// Reads what a stored row applies to. A row on one unit or on the System applies to no set of units. A rule for
        /// all units gives Viewer or Admin on all and nothing else, so a row for all units with another role, written by
        /// hand or by a newer release, applies to nothing and grants nothing.
        /// </summary>
        public static bool TryFrom(PermissionRule row, [NotNullWhen(true)] out AppliesTo? appliesTo)
        {
            appliesTo = row is { ScopeType: PermissionScopeType.AllUnits, ScopeId: null, Role: UserRole.Viewer or UserRole.UnitAdmin }
                ? AllUnits
                : null;
            return appliesTo is not null;
        }

        /// <summary>Every unit is on a level, so a rule for all units reaches each of them, whatever its level.</summary>
        public bool Reaches(UnitId unit)
        {
            _ = unit;
            return storedScope == PermissionScopeType.AllUnits;
        }
    }
}
