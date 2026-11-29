using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>Keeps the default-size guess of every Portfolio in a table of its own, keyed by the Portfolio's id.</summary>
    public sealed class DefaultSizeGuessStore(LighthouseAppContext context) : IDefaultSizeGuessStore
    {
        /// <remarks>
        /// A Portfolio stored without going through its settings (demo data, an import) has no record until the next
        /// start copies it, so until then its own columns are its guess.
        /// </remarks>
        public async Task<DefaultSizeGuessValues> For(UnitId portfolio, CancellationToken cancellationToken)
        {
            if (await context.Set<DefaultSizeGuess>().AsNoTracking().SingleOrDefaultAsync(guess => guess.PortfolioId == portfolio.Number, cancellationToken) is { } held)
            {
                return ValuesOf(held);
            }

            var stored = await context.Portfolios.AsNoTracking().SingleOrDefaultAsync(candidate => candidate.Id == portfolio.Number, cancellationToken)
                ?? throw NoPortfolio(portfolio, "read");

            return ValuesOf(DefaultSizeGuess.CopiedFrom(stored));
        }

        public async Task Stage(UnitId portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken)
        {
            if (await context.Set<DefaultSizeGuess>().FindAsync([portfolio.Number], cancellationToken) is { } held)
            {
                held.Take(values.DefaultAmountOfWorkItemsPerFeature, values.UsePercentileToCalculateDefaultAmountOfWorkItems, values.PercentileHistoryInDays, values.DefaultWorkItemPercentile, values.OverrideRealChildCountStates);
                return;
            }

            if (!await context.Portfolios.AnyAsync(candidate => candidate.Id == portfolio.Number, cancellationToken))
            {
                throw NoPortfolio(portfolio, "staged");
            }

            context.Set<DefaultSizeGuess>().Add(DefaultSizeGuess.FromValues(portfolio.Number, values.DefaultAmountOfWorkItemsPerFeature, values.UsePercentileToCalculateDefaultAmountOfWorkItems, values.PercentileHistoryInDays, values.DefaultWorkItemPercentile, values.OverrideRealChildCountStates));
        }

        public Task StageForNewPortfolio(Portfolio portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken)
        {
            context.Set<DefaultSizeGuess>().Add(DefaultSizeGuess.ForNewPortfolio(portfolio, values.DefaultAmountOfWorkItemsPerFeature, values.UsePercentileToCalculateDefaultAmountOfWorkItems, values.PercentileHistoryInDays, values.DefaultWorkItemPercentile, values.OverrideRealChildCountStates));
            return Task.CompletedTask;
        }

        private static DefaultSizeGuessValues ValuesOf(DefaultSizeGuess guess)
            => new(guess.DefaultAmountOfWorkItemsPerFeature, guess.UsePercentileToCalculateDefaultAmountOfWorkItems, guess.PercentileHistoryInDays,
                guess.DefaultWorkItemPercentile, [.. guess.OverrideRealChildCountStates]);

        private static InvalidOperationException NoPortfolio(UnitId portfolio, string what)
            => new($"No default-size guess can be {what} for {portfolio}: no Portfolio {portfolio.Number} is stored. Use a Portfolio that exists; the Portfolios list (GET /api/latest/portfolios) names them.");
    }
}
