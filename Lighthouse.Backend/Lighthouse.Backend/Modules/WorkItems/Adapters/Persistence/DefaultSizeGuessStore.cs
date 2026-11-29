using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>Keeps the default-size guess of every Portfolio in the Portfolio's own columns.</summary>
    public sealed class DefaultSizeGuessStore(LighthouseAppContext context) : IDefaultSizeGuessStore
    {
        public async Task<DefaultSizeGuessValues> For(UnitId portfolio, CancellationToken cancellationToken)
        {
            var stored = await context.Portfolios.AsNoTracking().SingleOrDefaultAsync(candidate => candidate.Id == portfolio.Number, cancellationToken)
                ?? throw NoPortfolio(portfolio, "read");

            return new DefaultSizeGuessValues(stored.DefaultAmountOfWorkItemsPerFeature, stored.UsePercentileToCalculateDefaultAmountOfWorkItems,
                stored.PercentileHistoryInDays, stored.DefaultWorkItemPercentile, [.. stored.OverrideRealChildCountStates]);
        }

        public async Task Stage(UnitId portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken)
        {
            var stored = await context.Portfolios.FindAsync([portfolio.Number], cancellationToken)
                ?? throw NoPortfolio(portfolio, "staged");

            Write(stored, values);
        }

        public Task StageForNewPortfolio(Portfolio portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken)
        {
            Write(portfolio, values);
            return Task.CompletedTask;
        }

        private static void Write(Portfolio portfolio, DefaultSizeGuessValues values)
        {
            portfolio.DefaultAmountOfWorkItemsPerFeature = values.DefaultAmountOfWorkItemsPerFeature;
            portfolio.UsePercentileToCalculateDefaultAmountOfWorkItems = values.UsePercentileToCalculateDefaultAmountOfWorkItems;
            portfolio.PercentileHistoryInDays = values.PercentileHistoryInDays;
            portfolio.DefaultWorkItemPercentile = values.DefaultWorkItemPercentile;
            portfolio.OverrideRealChildCountStates = [.. values.OverrideRealChildCountStates];
        }

        private static InvalidOperationException NoPortfolio(UnitId portfolio, string what)
            => new($"No default-size guess can be {what} for {portfolio}: no Portfolio {portfolio.Number} is stored. Use a Portfolio that exists; the Portfolios list (GET /api/latest/portfolios) names them.");
    }
}
