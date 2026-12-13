using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    public interface IFeatureRepository : IFeatureListReader
    {
        IEnumerable<Feature> GetAll();

        Feature? GetById(int id);

        void Add(Feature item);

        Task Save();

        /// <summary>
        /// The reference id of every Feature held, and nothing else about them. Reading a Feature brings
        /// its Portfolios, its work per team and what it depends on with it, which is a great deal of
        /// reading to answer whether an id names something this instance holds.
        /// </summary>
        IReadOnlyCollection<string> GetAllReferenceIds();

        /// <summary>
        /// The reference id and created date of every Feature held, including the ones stored only as the
        /// level above a Portfolio's own. Read once per fetch, for the same reason as the member above. A
        /// reference id stored more than once answers with its earliest known date; the empty date Jira sends
        /// for some migrated issues is not a known one.
        /// </summary>
        StoredFeatures GetStoredFeatureCreatedDates();

        /// <summary>
        /// The Features holding these reference ids and no others, in forecast order, each read whole as
        /// <see cref="GetAll"/> reads it. One database statement however many ids are asked
        /// for; an id nothing holds simply has no Feature in the answer.
        /// </summary>
        IReadOnlyList<Feature> FeaturesWithReferenceIds(IReadOnlyCollection<string> referenceIds);

        /// <summary>
        /// The Features holding these ids and no others, in forecast order, each read whole as
        /// <see cref="GetAll"/> reads it and tracked. An id nothing holds simply has no Feature
        /// in the answer.
        /// </summary>
        IReadOnlyList<Feature> FeaturesWithIds(IReadOnlyCollection<int> featureIds);

        /// <summary>
        /// The one Feature holding this reference id, read whole as <see cref="GetAll"/> reads it
        /// and tracked, or null when none does. Two Features holding it throw, as a lookup of one must.
        /// </summary>
        Feature? FeatureWithReferenceId(string referenceId);

        /// <summary>
        /// The Features any of these Teams has work in, in forecast order, tracked. Read with their Portfolios,
        /// their work per Team and those Teams, and what they depend on; a forecast round takes their forecasts
        /// from the forecast store.
        /// </summary>
        IReadOnlyList<Feature> FeaturesWorkedOnBy(IReadOnlyCollection<int> teamIds);

        /// <summary>
        /// The Features in which this Team has at least one work item, leaving out those still on the
        /// default size, in forecast order, each read whole as <see cref="GetAll"/> reads it
        /// and tracked. With <paramref name="onlyIn"/> set, only the Features in that state category.
        /// </summary>
        IReadOnlyList<Feature> FeaturesWithRealWorkForTeam(int teamId, StateCategories? onlyIn);

        /// <summary>
        /// The Done Features of this Portfolio, in forecast order, each read whole as
        /// <see cref="GetAll"/> reads it and tracked.
        /// </summary>
        IReadOnlyList<Feature> DoneFeaturesOfPortfolio(int portfolioId);

        /// <summary>
        /// The Doing or Done Features of this Portfolio, in forecast order, each read whole as
        /// <see cref="GetAll"/> reads it and tracked.
        /// </summary>
        IReadOnlyList<Feature> DoingOrDoneFeaturesOfPortfolio(int portfolioId);

        /// <summary>
        /// The To Do or Doing Features of this Portfolio, in forecast order, each read whole as
        /// <see cref="GetAll"/> reads it and tracked.
        /// </summary>
        IReadOnlyList<Feature> ToDoOrDoingFeaturesOfPortfolio(int portfolioId);

        /// <summary>
        /// The Features of this Portfolio in any of the To Do, Doing or Done categories, in forecast order,
        /// each read whole as <see cref="GetAll"/> reads it and tracked.
        /// </summary>
        IReadOnlyList<Feature> ToDoDoingOrDoneFeaturesOfPortfolio(int portfolioId);

        /// <summary>
        /// Every Feature of this Portfolio, in forecast order, each read whole as
        /// <see cref="GetAll"/> reads it and tracked. Unlike the list read of the same
        /// Portfolio, the change tracker sees it.
        /// </summary>
        IReadOnlyList<Feature> EveryFeatureOfPortfolio(int portfolioId);

        /// <summary>
        /// The earliest close of this Portfolio's Features that have one, or null when none of them is closed.
        /// </summary>
        DateTime? EarliestClosedDateOfPortfolio(int portfolioId);

        /// <summary>
        /// Every Feature the upper unit's query returned at its last refresh, held by it or not, read whole and tracked.
        /// Only that unit's refresh needs them: to drop the claims its query no longer makes.
        /// </summary>
        IReadOnlyList<Feature> EveryFeatureClaimedBy(int upperUnitId);

    }
}
