using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class PortfolioFeatureRefresh(
        ILogger<PortfolioFeatureRefresh> logger,
        FeatureSync featureSync,
        ParentFeatureRefresh parentFeatureRefresh,
        RemainingWorkRefresh remainingWorkRefresh,
        IDependencyRefreshReporter dependencyRefreshReporter,
        FetchShapeStore fetchShapes)
        : IPortfolioFeatureRefresh
    {
        // A query narrowed by no item type finds nothing, and a refresh would then remove everything the unit held.
        private SyncOutcome KeptBecauseItNeedsItemTypes(Unit unit)
        {
            logger.LogInformation("Not refreshing {UnitName}: it reads no item types, so its data is kept until one is ticked", unit.Name);
            return new SyncOutcome(SyncMode.Delta, 0, 0) { Reason = "needs item types" };
        }

        public async Task<SyncOutcome> UpdateFeaturesForPortfolio(PortfolioOnItsConnection portfolioOnItsConnection)
        {
            var portfolio = portfolioOnItsConnection.Portfolio;

            if (portfolio.NeedsItemTypes)
            {
                return KeptBecauseItNeedsItemTypes(portfolio);
            }

            logger.LogInformation("Updating Features for Portfolio {PortfolioName}", portfolio.Name);

            var fetchShape = await fetchShapes.ForPortfolio(portfolioOnItsConnection);

            var featureHalf = await featureSync.RefreshFeatures(portfolioOnItsConnection, fetchShape.Changed);
            await parentFeatureRefresh.RefreshParentFeatures(portfolioOnItsConnection, fetchShape.Changed, featureHalf.Downloaded);
            var outcome = featureHalf.Outcome with { Reason = fetchShape.Reason };

            await remainingWorkRefresh.UpdateRemainingWorkForPortfolio(portfolio, new Lazy<PortfolioOnItsConnection?>(portfolioOnItsConnection));

            await dependencyRefreshReporter.ReportOn(portfolio);

            await fetchShapes.RecordPortfolioFetch(portfolio, fetchShape);

            // Stryker disable once all: what an update completed is now said by the one "Update completed" summary line (Epic #5687), whose text UpdateServiceBase pins; this is Debug trace.
            logger.LogDebug("Done Updating Features for Portfolio {PortfolioName}", portfolio.Name);

            return outcome;
        }
    }
}
