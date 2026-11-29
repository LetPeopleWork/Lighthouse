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

        Task Stage(UnitId portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken);

        /// <summary>Keyed through the Portfolio itself, so the guess gets the Portfolio's id in the same save that creates the Portfolio.</summary>
        Task StageForNewPortfolio(Portfolio portfolio, DefaultSizeGuessValues values, CancellationToken cancellationToken);
    }
}
