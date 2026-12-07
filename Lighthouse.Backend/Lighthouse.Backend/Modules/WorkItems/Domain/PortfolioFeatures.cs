using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Domain
{
    /// <summary>
    /// The Features one Portfolio holds, read from Work Items rather than through the Portfolio, and the rules
    /// the Portfolio keeps over them.
    /// </summary>
    public sealed class PortfolioFeatures(Portfolio portfolio, IReadOnlyList<Feature> features)
    {
        public IReadOnlyList<Feature> All => features;

        public IReadOnlyCollection<int> LeafUnitIds => Feature.LeafUnitIdsOf(features);

        public IEnumerable<Feature> ToExtrapolate()
            => portfolio.InfersDefaultFeatureSize ? features.Where(feature => feature.IsOpenWithoutChildWorkItems) : [];

        public IEnumerable<Feature> ToOverrideWithDefaultSize(IReadOnlyCollection<string> overrideRealChildCountStates)
            => portfolio.InfersDefaultFeatureSize ? features.Where(feature => overrideRealChildCountStates.Contains(feature.State)) : [];

        /// <summary>
        /// Makes <paramref name="next"/> the Portfolio's Features, writing the join rows from the Feature side:
        /// a Feature it no longer holds drops the Portfolio, a new one gains it.
        /// </summary>
        public PortfolioFeatures Replace(IEnumerable<Feature> next)
        {
            var nextList = next.ToList();
            foreach (var dropped in features.Where(held => !nextList.Contains(held)))
            {
                dropped.IsNoLongerHeldBy(portfolio);
            }

            foreach (var kept in nextList)
            {
                kept.IsHeldBy(portfolio);
            }

            return new PortfolioFeatures(portfolio, nextList);
        }
    }
}
