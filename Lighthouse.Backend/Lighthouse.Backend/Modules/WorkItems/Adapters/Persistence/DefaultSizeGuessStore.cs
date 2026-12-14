using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>Keeps the default-size guess of every Portfolio in a table of its own, keyed by the Portfolio's id.</summary>
    public sealed class DefaultSizeGuessStore(LighthouseAppContext context, IOrganisationStructureQuery? structureQuery = null) : IDefaultSizeGuessStore
    {
        /// <remarks>A Portfolio stored without a record answers the guess its own columns hold.</remarks>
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

        public async Task<DefaultSizeGuessValues> For(Portfolio loaded, CancellationToken cancellationToken)
            => ValuesOf(await context.Set<DefaultSizeGuess>().AsNoTracking().SingleOrDefaultAsync(guess => guess.PortfolioId == loaded.Id, cancellationToken)
                ?? DefaultSizeGuess.CopiedFrom(loaded));

        /// <remarks>A Portfolio without a record yet is answered from its own columns, as <see cref="For"/> does, in the one read of the Portfolios.</remarks>
        public async Task<IReadOnlyDictionary<UnitId, DefaultSizeGuessValues>> All(CancellationToken cancellationToken)
        {
            var held = await context.Set<DefaultSizeGuess>().AsNoTracking().ToDictionaryAsync(guess => guess.PortfolioId, cancellationToken);
            var portfolios = await context.Portfolios.AsNoTracking().ToListAsync(cancellationToken);

            return portfolios.ToDictionary(
                portfolio => UnitId.ForPortfolio(portfolio.Id),
                portfolio => ValuesOf(held.TryGetValue(portfolio.Id, out var guess) ? guess : DefaultSizeGuess.CopiedFrom(portfolio)));
        }

        public async Task Stage(UnitId portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken)
            => await Stage(portfolio, values, new GuessedSizeUpdate.Keep(), cancellationToken);

        public async Task<DefaultSizeGuessValues> Stage(UnitId portfolio, DefaultSizeGuessValues values, GuessedSizeUpdate guessed, CancellationToken cancellationToken)
        {
            if (await TrackedHeldBy(portfolio, cancellationToken) is { } held)
            {
                held.Take(SettingsOf(values with { InfersDefaultFeatureSize = Guessed(guessed, held.InfersDefaultFeatureSize) }));
                return ValuesOf(held);
            }

            var stored = await context.Portfolios.AsNoTracking().SingleOrDefaultAsync(candidate => candidate.Id == portfolio.Number, cancellationToken)
                ?? throw NoPortfolio(portfolio, "staged");

            // The caller may name the unit by its number alone, so the guess takes the level of the unit as stored.
            var created = DefaultSizeGuess.FromValues(UnitId.Of(stored), SettingsOf(values with { InfersDefaultFeatureSize = Guessed(guessed, stored.InfersDefaultFeatureSize) }));
            if (await IsRightAboveTheLeafUnits(stored, cancellationToken))
            {
                context.Set<DefaultSizeGuess>().Add(created);
            }

            return ValuesOf(created);
        }

        // A guess staged earlier in this save is only in the change tracker, so it is looked for there first.
        private async Task<DefaultSizeGuess?> TrackedHeldBy(UnitId portfolio, CancellationToken cancellationToken)
            => context.Set<DefaultSizeGuess>().Local.SingleOrDefault(guess => guess.PortfolioId == portfolio.Number)
                ?? await context.Set<DefaultSizeGuess>().SingleOrDefaultAsync(guess => guess.PortfolioId == portfolio.Number, cancellationToken);

        private static bool Guessed(GuessedSizeUpdate guessed, bool whenKept)
            => guessed switch
            {
                GuessedSizeUpdate.Set set => set.Guessed,
                GuessedSizeUpdate.Keep => whenKept,
                _ => throw new InvalidOperationException($"A save of the default size asked for {guessed}, which is neither keeping nor setting whether the size is guessed. Handle the new update here."),
            };

        public async Task StageForNewPortfolio(Portfolio portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken)
        {
            if (await IsRightAboveTheLeafUnits(portfolio, cancellationToken))
            {
                context.Set<DefaultSizeGuess>().Add(DefaultSizeGuess.ForNewPortfolio(portfolio, SettingsOf(values)));
            }
        }

        // Only the upper units right above the leaf units guess the size of their items. Built without the structure,
        // only the level above the leaf units exists.
        private async Task<bool> IsRightAboveTheLeafUnits(Portfolio upperUnit, CancellationToken cancellationToken)
            => structureQuery is null
                || (await structureQuery.Structure(cancellationToken)).LevelRightAboveTheLeafUnits == LevelId.Of(upperUnit);

        public async Task StageForNewPortfolioFromItsColumns(Portfolio portfolio, CancellationToken cancellationToken)
        {
            if (await IsRightAboveTheLeafUnits(portfolio, cancellationToken))
            {
                context.Set<DefaultSizeGuess>().Add(DefaultSizeGuess.CopiedForNewPortfolio(portfolio));
            }
        }

        private static DefaultSizeGuessValues ValuesOf(DefaultSizeGuess guess)
        {
            var settings = guess.Settings();
            return new(settings.DefaultAmountOfWorkItemsPerFeature, settings.UsePercentileToCalculateDefaultAmountOfWorkItems, settings.PercentileHistoryInDays,
                settings.DefaultWorkItemPercentile, settings.OverrideRealChildCountStates, settings.InfersDefaultFeatureSize);
        }

        private static DefaultSizeGuessSettings SettingsOf(DefaultSizeGuessValues values)
            => new(values.DefaultAmountOfWorkItemsPerFeature, values.UsePercentileToCalculateDefaultAmountOfWorkItems, values.PercentileHistoryInDays,
                values.DefaultWorkItemPercentile, values.OverrideRealChildCountStates, values.InfersDefaultFeatureSize);

        private static InvalidOperationException NoPortfolio(UnitId portfolio, string what)
            => new($"No default-size guess can be {what} for {portfolio}: no Portfolio {portfolio.Number} is stored. Use a Portfolio that exists; the Portfolios list (GET /api/latest/portfolios) names them.");
    }
}
