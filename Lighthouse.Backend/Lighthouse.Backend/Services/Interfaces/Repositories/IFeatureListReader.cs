using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    /// <summary>
    /// What the Features list reads, and nothing it could write with. Everything returned is read without
    /// tracking, so nothing handed out here can reach a save.
    /// </summary>
    public interface IFeatureListReader
    {
        /// <summary>
        /// The Features of one Portfolio in forecast order, each with its Portfolios, its work per Team and those
        /// Teams, and what it depends on. Nothing is tracked.
        /// </summary>
        IReadOnlyList<Feature> FeaturesOfPortfolio(int portfolioId);

        /// <summary>
        /// The Features of one Portfolio in forecast order with their work per unit and what they depend on.
        /// <see cref="Feature.Portfolios"/> is empty on all of them, so nothing returned may name a Feature's
        /// Portfolios or be saved. Nothing is tracked.
        /// </summary>
        IReadOnlyList<Feature> FeaturesOfPortfolioWithoutTheirPortfolios(int portfolioId);

        /// <summary>
        /// The Features of several Portfolios in one read, grouped by Portfolio id, each group read exactly as
        /// <see cref="FeaturesOfPortfolio"/> reads it. Every id asked for is a key, with an empty list when the
        /// Portfolio holds no Feature. A Feature in two Portfolios is one object in both groups. Nothing is tracked.
        /// </summary>
        IReadOnlyDictionary<int, IReadOnlyList<Feature>> FeaturesOfPortfolios(IReadOnlyCollection<int> portfolioIds);

        /// <summary>
        /// The Features one Team has work in, across Portfolios, read exactly as <see cref="FeaturesOfPortfolio"/> reads them.
        /// </summary>
        IReadOnlyList<Feature> FeaturesOfTeam(int teamId);

        /// <summary>
        /// Which of the given references an item held by a unit on the level right above this upper unit's level holds, each
        /// once, or nothing when the unit's level has no level above. Nothing is tracked.
        /// </summary>
        Task<IReadOnlyCollection<string>?> ReferencesHeldOnTheLevelAbove(int upperUnitId, IReadOnlyCollection<string> references, CancellationToken cancellationToken);

        /// <summary>
        /// The Features the upper unit's query returns that another upper unit holds: each one's reference id and the
        /// number of the unit that holds it. Nothing is tracked.
        /// </summary>
        IReadOnlyDictionary<string, int> ClaimedButHeldElsewhere(int upperUnitId);

        /// <summary>
        /// Every Feature held, in forecast order, with its Portfolios, its work per Team and those Teams, and what
        /// it depends on. With the forecasts it asks Forecasting for, that is everything the dependency decision
        /// reads. Nothing is tracked, yet a Team or Portfolio
        /// shared by several Features is still one object, as in a tracked read. Read only: nothing returned
        /// here may be saved.
        /// </summary>
        IReadOnlyList<Feature> WholeGraphWithoutHistograms();

        /// <summary>
        /// The parents the given reference ids name, as far as this instance holds them: reference, name, link
        /// and the Portfolios each sits in, and nothing else of the Feature. An id nothing holds is not in the
        /// answer; one held by several Features answers once per Feature, so the caller can choose the copy its
        /// reader may see.
        /// </summary>
        IReadOnlyList<FeatureParent> ParentsOf(IReadOnlyCollection<string> referenceIds);
    }

    /// <summary>A parent as the list names it. <see cref="PortfolioIds"/> is what decides whether a reader may see it.</summary>
    public sealed record FeatureParent(string ReferenceId, string Name, string Url, IReadOnlyCollection<int> PortfolioIds);
}
