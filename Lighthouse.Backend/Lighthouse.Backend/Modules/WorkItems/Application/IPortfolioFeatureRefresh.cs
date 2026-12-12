using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public interface IPortfolioFeatureRefresh
    {
        Task<SyncOutcome> UpdateFeaturesForPortfolio(PortfolioOnItsConnection portfolioOnItsConnection);
    }
}
