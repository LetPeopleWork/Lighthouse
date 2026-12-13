using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public interface IUpperUnitRefresh
    {
        Task<SyncOutcome> UpdateFeaturesForPortfolio(PortfolioOnItsConnection portfolioOnItsConnection);
    }
}
