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

        /// <summary>Every Portfolio's guess in one read, so a list does not read one per Portfolio.</summary>
        Task<IReadOnlyDictionary<UnitId, DefaultSizeGuessValues>> All(CancellationToken cancellationToken);

        Task Stage(UnitId portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken);

        /// <summary>Keyed through the Portfolio itself, so the guess gets the Portfolio's id in the same save that creates the Portfolio.</summary>
        Task StageForNewPortfolio(Portfolio portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken);

        /// <summary>For a Portfolio stored without going through its settings: the guess its own columns hold.</summary>
        Task StageForNewPortfolioFromItsColumns(Portfolio portfolio, CancellationToken cancellationToken);
    }
}
