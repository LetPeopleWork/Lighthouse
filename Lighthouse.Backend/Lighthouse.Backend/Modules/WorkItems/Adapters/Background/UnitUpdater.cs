using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Background
{
    /// <summary>The one refresh of a unit, which runs the steps of the unit's level.</summary>
    public sealed class UnitUpdater : IUnitRefresh
    {
        public void TriggerUpdate(UnitId unit)
        {
            // Declared ahead of the refresh, so the scenarios that call it compile and fail on what it leaves undone.
        }
    }
}
