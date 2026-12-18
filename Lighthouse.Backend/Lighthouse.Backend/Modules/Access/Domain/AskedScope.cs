using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>
    /// The scope a caller asks for on the wire. With a level, the number names the unit on that level. An older client
    /// sends no level: its Team is the leaf unit with that number, and its Portfolio the upper unit with that number, on
    /// whichever level it sits, since upper units of every level share one number counter.
    /// </summary>
    public static class AskedScope
    {
        /// <param name="upperUnitNumbered">The upper unit a number names, on its own level, asked only for an older client's Portfolio.</param>
        public static async Task<PermissionScope> ReadAsync(PermissionScopeType kind, int? level, int? number, Func<int, CancellationToken, Task<UnitId>> upperUnitNumbered, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(upperUnitNumbered);
            return (kind, level, number) switch
            {
                (_, int, _) => PermissionScope.FromStored(kind, level, number),
                (PermissionScopeType.Team, null, int leafUnit) => PermissionScope.On(UnitId.ForTeam(leafUnit)),
                (PermissionScopeType.Portfolio, null, int upperUnit) => PermissionScope.On(await upperUnitNumbered(upperUnit, cancellationToken)),
                _ => PermissionScope.FromStored(kind, null, number),
            };
        }
    }
}
