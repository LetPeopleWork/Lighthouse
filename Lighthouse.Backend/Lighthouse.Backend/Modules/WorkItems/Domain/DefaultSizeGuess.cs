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

        public static DefaultSizeGuess FromValues(int portfolioId, DefaultSizeGuessSettings settings)
        {
            var guess = new DefaultSizeGuess { PortfolioId = portfolioId };
            guess.Take(settings);
            return guess;
        }

        /// <summary>Keyed through the Portfolio itself, so the save that gives the Portfolio its id gives the guess the same one.</summary>
        public static DefaultSizeGuess ForNewPortfolio(Portfolio portfolio, DefaultSizeGuessSettings settings)
        {
            var guess = new DefaultSizeGuess { Portfolio = portfolio };
            guess.Take(settings);
            return guess;
        }

        /// <summary>The guess a Portfolio of the previous release held in its own columns.</summary>
        public static DefaultSizeGuess CopiedFrom(Portfolio portfolio)
        {
            var guess = new DefaultSizeGuess { PortfolioId = portfolio.Id };
            guess.TakeTheColumnsOf(portfolio);
            return guess;
        }

        public void Take(DefaultSizeGuessSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            DefaultAmountOfWorkItemsPerFeature = settings.DefaultAmountOfWorkItemsPerFeature;
            UsePercentileToCalculateDefaultAmountOfWorkItems = settings.UsePercentileToCalculateDefaultAmountOfWorkItems;
            PercentileHistoryInDays = settings.PercentileHistoryInDays;
            DefaultWorkItemPercentile = settings.DefaultWorkItemPercentile;
            OverrideRealChildCountStates = [.. settings.OverrideRealChildCountStates];
        }

        public DefaultSizeGuessSettings Settings()
            => new(DefaultAmountOfWorkItemsPerFeature, UsePercentileToCalculateDefaultAmountOfWorkItems, PercentileHistoryInDays,
                DefaultWorkItemPercentile, [.. OverrideRealChildCountStates]);

        /// <summary>
        /// A rolled-back release saved the Portfolio's columns without this record, so on the next start the columns
        /// are the newer values and the record takes them.
        /// </summary>
        public void TakeTheColumnsOf(Portfolio portfolio)
            => Take(new DefaultSizeGuessSettings(portfolio.DefaultAmountOfWorkItemsPerFeature, portfolio.UsePercentileToCalculateDefaultAmountOfWorkItems,
                portfolio.PercentileHistoryInDays, portfolio.DefaultWorkItemPercentile, portfolio.OverrideRealChildCountStates));
    }
}
