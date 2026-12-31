using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>Reads Features and the work in them by their ids, in one batch however many are asked for.</summary>
    public interface IFeatureWorkReader
    {
        /// <summary>The Features by ascending id, with their work and the units that hold them, to be read and not changed. An id no Feature has is left out.</summary>
        Task<IReadOnlyList<Feature>> FeaturesWithTheirWork(IReadOnlyCollection<int> featureIds);

        /// <summary>
        /// The children of each given item, by the id of that item, with their work and the units that hold them, to be read and
        /// not changed: the Features that name it as parent and that a unit on the level directly below it holds. An item that
        /// no unit holds has no level, so every Feature naming it is its child. An item without children is answered with an
        /// empty list.
        /// </summary>
        Task<IReadOnlyDictionary<int, IReadOnlyList<Feature>>> ChildrenOf(IReadOnlyCollection<int> itemIds, StructureRead structure);

        /// <summary>
        /// The ids of the portfolios the given team does work for, and nothing else about them. Reading a
        /// portfolio brings every feature and its work with it, which is far more reading
        /// than a refresh trigger needs to decide which portfolios its team just made stale.
        /// </summary>
        IReadOnlyCollection<int> GetPortfolioIdsForTeam(int teamId);

        /// <summary>
        /// The ids of the Teams working on any Feature of this portfolio, each once, and nothing else. Empty when
        /// the portfolio holds no Feature a Team works on, or there is no such portfolio.
        /// </summary>
        IReadOnlyCollection<int> TeamIdsOf(int portfolioId);

        /// <summary>
        /// The ids of the portfolios any of the given teams does work for, each once, in one read.
        /// </summary>
        IReadOnlyCollection<int> GetPortfolioIdsForTeams(IReadOnlyCollection<int> teamIds);
    }
}
