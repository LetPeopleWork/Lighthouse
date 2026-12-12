using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class WorkItemService(
        IPortfolioFeatureRefresh portfolioFeatureRefresh,
        ITeamWorkItemRefresh teamWorkItemRefresh)
        : IWorkItemService
    {
        public Task<SyncOutcome> UpdateFeaturesForPortfolio(PortfolioOnItsConnection portfolioOnItsConnection)
            => portfolioFeatureRefresh.UpdateFeaturesForPortfolio(portfolioOnItsConnection);

        public Task<SyncOutcome> UpdateWorkItemsForTeam(TeamOnItsConnection teamOnItsConnection)
            => teamWorkItemRefresh.UpdateWorkItemsForTeam(teamOnItsConnection);
    }
}
