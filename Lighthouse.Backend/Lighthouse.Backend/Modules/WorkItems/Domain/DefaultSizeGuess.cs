using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Domain
{
    /// <summary>How a Portfolio guesses the size of a Feature whose children are not known yet, kept by Work Items under the Portfolio's id.</summary>
    public sealed class DefaultSizeGuess
    {
        private DefaultSizeGuess()
        {
        }

        public int PortfolioId { get; private set; }

        public Portfolio? Portfolio { get; private set; }

        public int DefaultAmountOfWorkItemsPerFeature { get; private set; }

        public bool UsePercentileToCalculateDefaultAmountOfWorkItems { get; private set; }

        public int? PercentileHistoryInDays { get; private set; }

        public int DefaultWorkItemPercentile { get; private set; }

        public List<string> OverrideRealChildCountStates { get; private set; } = [];

        public static DefaultSizeGuess FromValues(int portfolioId, int defaultAmountOfWorkItemsPerFeature, bool usePercentile, int? percentileHistoryInDays, int defaultWorkItemPercentile, IReadOnlyList<string> overrideRealChildCountStates)
        {
            var guess = new DefaultSizeGuess { PortfolioId = portfolioId };
            guess.Take(defaultAmountOfWorkItemsPerFeature, usePercentile, percentileHistoryInDays, defaultWorkItemPercentile, overrideRealChildCountStates);
            return guess;
        }

        /// <summary>Keyed through the Portfolio itself, so the save that gives the Portfolio its id gives the guess the same one.</summary>
        public static DefaultSizeGuess ForNewPortfolio(Portfolio portfolio, int defaultAmountOfWorkItemsPerFeature, bool usePercentile, int? percentileHistoryInDays, int defaultWorkItemPercentile, IReadOnlyList<string> overrideRealChildCountStates)
        {
            var guess = new DefaultSizeGuess { Portfolio = portfolio };
            guess.Take(defaultAmountOfWorkItemsPerFeature, usePercentile, percentileHistoryInDays, defaultWorkItemPercentile, overrideRealChildCountStates);
            return guess;
        }

        /// <summary>The guess a Portfolio of the previous release held in its own columns.</summary>
        public static DefaultSizeGuess CopiedFrom(Portfolio portfolio)
            => FromValues(portfolio.Id, portfolio.DefaultAmountOfWorkItemsPerFeature, portfolio.UsePercentileToCalculateDefaultAmountOfWorkItems,
                portfolio.PercentileHistoryInDays, portfolio.DefaultWorkItemPercentile, portfolio.OverrideRealChildCountStates);

        public void Take(int defaultAmountOfWorkItemsPerFeature, bool usePercentile, int? percentileHistoryInDays, int defaultWorkItemPercentile, IReadOnlyList<string> overrideRealChildCountStates)
        {
            DefaultAmountOfWorkItemsPerFeature = defaultAmountOfWorkItemsPerFeature;
            UsePercentileToCalculateDefaultAmountOfWorkItems = usePercentile;
            PercentileHistoryInDays = percentileHistoryInDays;
            DefaultWorkItemPercentile = defaultWorkItemPercentile;
            OverrideRealChildCountStates = [.. overrideRealChildCountStates];
        }

        /// <summary>
        /// A rolled-back release saved the Portfolio's columns without this record, so on the next start the columns
        /// are the newer values and the record takes them.
        /// </summary>
        public void TakeTheColumnsOf(Portfolio portfolio)
            => Take(portfolio.DefaultAmountOfWorkItemsPerFeature, portfolio.UsePercentileToCalculateDefaultAmountOfWorkItems,
                portfolio.PercentileHistoryInDays, portfolio.DefaultWorkItemPercentile, portfolio.OverrideRealChildCountStates);
    }
}
