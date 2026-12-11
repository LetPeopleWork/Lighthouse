using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>
    /// Reads and stages the default-size guess of every Portfolio. Staging only adds to the request's unit of work: the
    /// save of the Portfolio commits both together, and a refused save drops the staged guess with the unit of work.
    /// </summary>
    public interface IDefaultSizeGuessStore
    {
        Task<DefaultSizeGuessValues> For(UnitId portfolio, CancellationToken cancellationToken);

        /// <summary>The same read for a Portfolio the caller has already loaded, so a Portfolio without a record is answered from it and not read a second time.</summary>
        Task<DefaultSizeGuessValues> For(Portfolio loaded, CancellationToken cancellationToken);

        /// <summary>Every Portfolio's guess in one read, so a list does not read one per Portfolio.</summary>
        Task<IReadOnlyDictionary<UnitId, DefaultSizeGuessValues>> All(CancellationToken cancellationToken);

        /// <summary>Stages the settings and leaves whether the size is guessed as the record holds it.</summary>
        Task Stage(UnitId portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken);

        /// <returns>The guess as it is held once the request is saved.</returns>
        Task<DefaultSizeGuessValues> Stage(UnitId portfolio, DefaultSizeGuessValues values, GuessedSizeUpdate guessed, CancellationToken cancellationToken);

        /// <summary>Keyed through the Portfolio itself, so the guess gets the Portfolio's id in the same save that creates the Portfolio. Whether the size is guessed is what the new Portfolio itself says.</summary>
        Task StageForNewPortfolio(Portfolio portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken);

        /// <summary>For a Portfolio stored without going through its settings: the guess its own columns hold.</summary>
        Task StageForNewPortfolioFromItsColumns(Portfolio portfolio, CancellationToken cancellationToken);
    }
}
