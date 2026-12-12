using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.UpdateQueue;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class DefaultFeatureSize(
        ILogger<DefaultFeatureSize> logger,
        ILighthouseClock clock,
        UpdateCancellationContext cancellationContext,
        IDefaultSizeGuessStore defaultSizeGuessStore,
        IPortfolioMetricsService portfolioMetricsService)
    {
        private readonly Dictionary<int, int> defaultWorkItemsBasedOnPercentile = new();

        private readonly Dictionary<int, DefaultSizeGuessValues> defaultSizeGuesses = new();

        public async Task Load(Portfolio portfolio)
        {
            defaultWorkItemsBasedOnPercentile.Remove(portfolio.Id);
            var guess = await defaultSizeGuessStore.For(UnitId.ForPortfolio(portfolio.Id), cancellationContext.Current);
            defaultSizeGuesses[portfolio.Id] = guess;
        }

        public bool InfersDefaultFeatureSize(Portfolio portfolio)
            => defaultSizeGuesses.TryGetValue(portfolio.Id, out var guess) && guess.InfersDefaultFeatureSize;

        public IReadOnlyList<string> OverrideRealChildCountStates(Portfolio portfolio)
            => defaultSizeGuesses[portfolio.Id].OverrideRealChildCountStates;

        public int GetExtrapolatedRemainingWork(Portfolio portfolio, Feature feature)
        {
            if (feature.EstimatedSize > 0)
            {
                return feature.EstimatedSize;
            }

            return GetDefaultRemainingWork(portfolio);
        }

        public int GetDefaultRemainingWork(Portfolio portfolio)
        {
            if (defaultWorkItemsBasedOnPercentile.TryGetValue(portfolio.Id, out var defaultItems))
            {
                return defaultItems;
            }

            var guess = defaultSizeGuesses[portfolio.Id];
            defaultItems = guess.DefaultAmountOfWorkItemsPerFeature;

            if (guess.UsePercentileToCalculateDefaultAmountOfWorkItems)
            {
                // Stryker disable once all: trace of the percentile branch; the UsePercentileToCalculateDefaultAmountOfWorkItems guard above is mutated on its own and killed.
                logger.LogDebug("Using Percentile to Calculate Default Amount of Work Items for Project {Project}", portfolio.Name);

                // Bug #5567 decision 4: both stay UTC instants. A history window is an offset from now,
                // not a calendar day; an off-by-one only widens the percentile's sample.
                var endDate = clock.Now.UtcDateTime;

                var historyInDays = guess.PercentileHistoryInDays is int configuredDays and > 0 ? configuredDays : Portfolio.DefaultPercentileHistoryInDays;
                var startDate = endDate.AddDays(-historyInDays);
                var closedFeatures = portfolioMetricsService.GetCycleTimeDataForPortfolio(portfolio, startDate, endDate);

                var historicalFeatureSize = closedFeatures.Where(f => f.Size > 0).Select(f => f.Size);

                // Stryker disable once all: covers the join separator too — the joined sample exists for this message; the percentile is computed from the sequence, not the string.
                logger.LogDebug("Features had following number of child items: {ChildItems}", string.Join(",", historicalFeatureSize));

                if (historicalFeatureSize.Any())
                {
                    defaultItems = PercentileCalculator.CalculatePercentile(historicalFeatureSize.ToList(), guess.DefaultWorkItemPercentile);

                    // Stryker disable once all: reports the value CalculatePercentile just returned; the value is what the caller uses, the sentence is not.
                    logger.LogDebug("{Percentile} Percentile Based on Last {Days} days is {DefaultItems}", guess.DefaultWorkItemPercentile, historyInDays, defaultItems);
                }
            }

            defaultWorkItemsBasedOnPercentile.Add(portfolio.Id, defaultItems);
            return defaultItems;
        }
    }
}
