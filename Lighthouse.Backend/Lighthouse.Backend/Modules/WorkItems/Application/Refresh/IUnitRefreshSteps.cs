using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Refresh
{
    /// <summary>The steps a refresh runs for the units of one level.</summary>
    public interface IUnitRefreshSteps
    {
        LevelRole Role { get; }

        void TriggerUpdate(int id);
    }
}
