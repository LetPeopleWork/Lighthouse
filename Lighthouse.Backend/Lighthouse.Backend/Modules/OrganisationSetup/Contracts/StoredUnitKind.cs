using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>Translates between a unit and the kinds stored with an owner, a report or a permission scope. The stored values never change.</summary>
    public static class StoredUnitKind
    {
        public static UnitId UnitOf(OwnerType kind, int id) => default;

        public static UnitId UnitOf(ReportOwnerKind kind, int id) => default;

        public static UnitId UnitOf(PermissionScopeType kind, int id) => default;

        public static OwnerType OwnerTypeOf(UnitId unit) => default;

        public static ReportOwnerKind ReportOwnerKindOf(UnitId unit) => default;

        public static PermissionScopeType PermissionScopeTypeOf(UnitId unit) => default;
    }
}
