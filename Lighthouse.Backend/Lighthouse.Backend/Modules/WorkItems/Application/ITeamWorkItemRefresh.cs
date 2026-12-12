using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public interface ITeamWorkItemRefresh
    {
        Task<SyncOutcome> UpdateWorkItemsForTeam(TeamOnItsConnection teamOnItsConnection);
    }
}
