using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>The item types a unit reads once its connection maps types to its level, or that it has none to read.</summary>
    public sealed record PlannedSubset(UnitId Unit, IReadOnlyList<string> Types, bool NeedsItemTypes)
    {
        /// <summary>The types the unit reads that its connection lists for its level, in the list's spelling; any other type is dropped.</summary>
        internal static PlannedSubset Within(ConnectionMapping mapping, WorkTrackingSystemOptionsOwner unit, WorkTrackingSystems tracker)
        {
            var level = LevelId.Of(unit);
            var listed = mapping.TypesOn(level);
            var kept = unit.WorkItemTypes.Where(type => listed.Contains(type, StringComparer.OrdinalIgnoreCase));
            IReadOnlyList<string> types = mapping.Resolve(level, kept) is ResolveOutcome.MappedSubset subset ? subset.Types : [];
            return new PlannedSubset(UnitOf(unit), types, ConnectionMapping.NeedsItemTypes(tracker, types));
        }

        internal static UnitId UnitOf(WorkTrackingSystemOptionsOwner unit) => new(LevelId.Of(unit).Key, unit.Id);

        internal IReadOnlyList<string> TypesDroppedFrom(WorkTrackingSystemOptionsOwner unit)
            => [.. unit.WorkItemTypes.Where(type => !Types.Contains(type, StringComparer.OrdinalIgnoreCase))];

        internal bool IsReadBy(WorkTrackingSystemOptionsOwner unit) => unit.ReadsExactly(Types, NeedsItemTypes);

        internal void ApplyTo(WorkTrackingSystemOptionsOwner unit) => unit.ReadOnly(Types, NeedsItemTypes);
    }
}
