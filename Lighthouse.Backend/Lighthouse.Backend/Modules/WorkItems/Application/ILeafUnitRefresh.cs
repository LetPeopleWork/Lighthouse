using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public interface ILeafUnitRefresh
    {
        Task<SyncOutcome> UpdateWorkItemsForTeam(TeamOnItsConnection teamOnItsConnection);
    }
}
