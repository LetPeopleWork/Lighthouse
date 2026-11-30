using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>Refreshes one unit from its tracker, with the steps its level needs.</summary>
    public interface IUnitRefresh
    {
        void TriggerUpdate(UnitId unit);
    }
}
