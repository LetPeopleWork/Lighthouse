using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// Answers each Portfolio's default-size guess from the Portfolio's own columns, as a Portfolio the upgrade has not
    /// reached answers, for fixtures that hold no database. A Portfolio the lookup does not know answers the defaults of
    /// a new Portfolio. Staging keeps nothing.
    /// </summary>
    public sealed class SizeGuessFromTheColumns(Func<int, Portfolio?> portfolioWithId) : IDefaultSizeGuessStore
    {
        public Task<DefaultSizeGuessValues> For(UnitId portfolio, CancellationToken cancellationToken)
            => Task.FromResult(ColumnsOf(portfolioWithId(portfolio.Number) ?? new Portfolio()));

        public static DefaultSizeGuessValues ColumnsOf(Portfolio portfolio)
            => new(portfolio.DefaultAmountOfWorkItemsPerFeature, portfolio.UsePercentileToCalculateDefaultAmountOfWorkItems, portfolio.PercentileHistoryInDays,
                portfolio.DefaultWorkItemPercentile, [.. portfolio.OverrideRealChildCountStates], portfolio.InfersDefaultFeatureSize);

        public Task<IReadOnlyDictionary<UnitId, DefaultSizeGuessValues>> All(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyDictionary<UnitId, DefaultSizeGuessValues>>(new Dictionary<UnitId, DefaultSizeGuessValues>());

        public Task StageForNewPortfolioFromItsColumns(Portfolio portfolio, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task Stage(UnitId portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StageForNewPortfolio(Portfolio portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
