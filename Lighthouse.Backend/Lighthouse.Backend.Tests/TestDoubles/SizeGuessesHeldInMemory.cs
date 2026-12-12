using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// Every Portfolio's default-size guess held in a dictionary, for a refresh driven without a database. A Portfolio
    /// with nothing staged answers the defaults of a new Portfolio, and staging keeps what the record would keep.
    /// </summary>
    public sealed class SizeGuessesHeldInMemory : IDefaultSizeGuessStore
    {
        private readonly Dictionary<UnitId, DefaultSizeGuessValues> held = [];

        /// <summary>Stages what an owner's settings save sends, the way the settings route stages it.</summary>
        public Task<DefaultSizeGuessValues> TakeTheSettings(Portfolio portfolio, PortfolioSettingDto sent)
            => Stage(UnitId.ForPortfolio(portfolio.Id), sent.ToDefaultSizeGuess(), sent.ToGuessedSizeUpdate(), CancellationToken.None);

        public Task<DefaultSizeGuessValues> For(UnitId portfolio, CancellationToken cancellationToken) => Task.FromResult(HeldFor(portfolio));

        public Task<DefaultSizeGuessValues> For(Portfolio loaded, CancellationToken cancellationToken) => For(UnitId.ForPortfolio(loaded.Id), cancellationToken);

        public Task<IReadOnlyDictionary<UnitId, DefaultSizeGuessValues>> All(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyDictionary<UnitId, DefaultSizeGuessValues>>(new Dictionary<UnitId, DefaultSizeGuessValues>(held));

        public Task Stage(UnitId portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken)
            => Stage(portfolio, values, new GuessedSizeUpdate.Keep(), cancellationToken);

        public Task<DefaultSizeGuessValues> Stage(UnitId portfolio, DefaultSizeGuessValues values, GuessedSizeUpdate guessed, CancellationToken cancellationToken)
        {
            var staged = values with { InfersDefaultFeatureSize = guessed is GuessedSizeUpdate.Set set ? set.Guessed : HeldFor(portfolio).InfersDefaultFeatureSize };
            held[portfolio] = staged;
            return Task.FromResult(staged);
        }

        public Task StageForNewPortfolio(Portfolio portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken)
        {
            held[UnitId.ForPortfolio(portfolio.Id)] = values;
            return Task.CompletedTask;
        }

        public Task StageForNewPortfolioFromItsColumns(Portfolio portfolio, CancellationToken cancellationToken)
        {
            held[UnitId.ForPortfolio(portfolio.Id)] = SizeGuessFromTheColumns.ColumnsOf(portfolio);
            return Task.CompletedTask;
        }

        private DefaultSizeGuessValues HeldFor(UnitId portfolio) => held.GetValueOrDefault(portfolio) ?? SizeGuessFromTheColumns.ColumnsOf(new Portfolio());
    }
}
