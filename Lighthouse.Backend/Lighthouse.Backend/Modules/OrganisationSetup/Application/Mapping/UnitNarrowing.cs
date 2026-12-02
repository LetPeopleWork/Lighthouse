using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <summary>What a mapping edit does to the types of one unit on the edited level.</summary>
    /// <param name="Unit">The unit as the database holds it, untracked.</param>
    public sealed record UnitNarrowing(WorkTrackingSystemOptionsOwner Unit, UnitId Id, SubsetChange Change)
    {
        /// <summary>The unit stops reading a type, so the admin is shown it before the edit.</summary>
        public bool StopsReadingAType => Change is SubsetChange.Narrowed;

        /// <summary>The types the unit ticked that its level no longer lists, in the unit's spelling.</summary>
        public IReadOnlyList<string> StoppedTypes => Change is SubsetChange.Narrowed narrowed ? narrowed.Dropped : [];

        public bool IsRewritten => Change is not SubsetChange.Unchanged;

        public IReadOnlyList<string> TypesAfter => Change switch
        {
            SubsetChange.Narrowed narrowed => narrowed.Types,
            SubsetChange.Respelled respelled => respelled.Types,
            _ => Unit.WorkItemTypes,
        };
    }
}
