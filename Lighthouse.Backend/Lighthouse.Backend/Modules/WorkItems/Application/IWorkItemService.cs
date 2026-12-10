using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public interface IWorkItemService
    {
        Task<SyncOutcome> UpdateFeaturesForPortfolio(PortfolioOnItsConnection portfolioOnItsConnection);

        Task<SyncOutcome> UpdateWorkItemsForTeam(TeamOnItsConnection teamOnItsConnection);
    }
}
