using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    public interface IFeatureBlockedTransitionRepository
    {
        void Add(FeatureBlockedTransition item);

        void Update(FeatureBlockedTransition item);

        Task Save();

        /// <summary>
        /// The open blocked spells of <paramref name="featureId"/> in the upper unit <paramref name="portfolioId"/>, tracked, the
        /// latest start first, and none when it is not blocked there now. Each unit judges blocked by its own rule. A second one
        /// is never opened, but stored data may hold one, and then both have to be closed.
        /// </summary>
        IReadOnlyList<FeatureBlockedTransition> GetOpenSpells(int portfolioId, int featureId);

        /// <summary>
        /// The open blocked spell of each blocked item of the upper unit <paramref name="portfolioId"/>, keyed by item id. Of two
        /// open spells of one item it is the one that started last.
        /// </summary>
        Dictionary<int, FeatureBlockedTransition> GetOpenSpellsForPortfolio(int portfolioId);

        /// <summary>
        /// The blocked spells in <paramref name="portfolioId"/> that were open on <paramref name="date"/>,
        /// carrying their EnteredAt so a historic read can report how long a feature had been blocked as of
        /// that day.
        /// </summary>
        IReadOnlyList<FeatureBlockedTransition> GetBlockedTransitionsAt(int portfolioId, DateOnly date);

        /// <summary>
        /// Which of <paramref name="featureIds"/> have any blocked history at all in
        /// <paramref name="portfolioId"/>. A feature with none predates blocked-history capture, so a
        /// historic read has nothing to answer from and falls back to the live rule; a feature WITH history
        /// but no covering spell reads not blocked: absence of a spell is evidence, not a gap.
        /// </summary>
        IReadOnlyList<int> GetFeatureIdsWithBlockedHistory(int portfolioId, IReadOnlyCollection<int> featureIds);
    }
}
