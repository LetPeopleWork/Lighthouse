using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Lighthouse.Backend.Services.Implementation.Repositories
{
    public class FeatureRepository : RepositoryBase<Feature>, IFeatureRepository
    {
        private const int MostReadsOfAList = 3;

        private readonly IFeatureOrdering featureOrdering;

        public FeatureRepository(LighthouseAppContext context, IFeatureOrdering featureOrdering, ILogger<FeatureRepository> logger) : base(context, (context) => context.Features, logger)
        {
            this.featureOrdering = featureOrdering;
        }

        public override IEnumerable<Feature> GetAll()
        {
            return featureOrdering.Order(GetFeatures().ToList());
        }

        protected override IQueryable<Feature> GetAllByPredicate(Expression<Func<Feature, bool>> predicate)
        {
            return featureOrdering.Order(GetFeatures().Where(predicate).AsEnumerable()).AsQueryable();
        }

        public override Feature? GetById(int id)
        {
            return GetFeatures().SingleOrDefault(f => f.Id == id);
        }

        protected override Feature? GetByPredicate(Expression<Func<Feature, bool>> predicate)
        {
            return GetFeatures().SingleOrDefault(predicate);
        }

        public DateTime? EarliestClosedDateOfPortfolio(int portfolioId)
            => OfUpperUnit(Context.Features, portfolioId)
                .Where(feature => feature.ClosedDate != null)
                .Min(feature => feature.ClosedDate);

        public IReadOnlyCollection<string> GetAllReferenceIds()
        {
            return Context.Features.Select(feature => feature.ReferenceId).ToList();
        }

        public StoredFeatures GetStoredFeatureCreatedDates()
            => new(Context.Features
                .Select(feature => new { feature.ReferenceId, feature.CreatedDate })
                .AsEnumerable()
                .GroupBy(feature => feature.ReferenceId, StringComparer.Ordinal)
                .ToDictionary(
                    sameId => sameId.Key,
                    sameId => sameId.Select(feature => feature.CreatedDate).Where(created => created != DateTime.MinValue).Min(),
                    StringComparer.Ordinal));

        public IReadOnlyList<Feature> WholeGraphWithoutHistograms()
            => UntrackedListRead(GetFeatures());

        public IReadOnlyList<Feature> FeaturesWorkedOnBy(IReadOnlyCollection<int> teamIds)
            => WholeFeaturesWhere(feature => feature.FeatureWork.Any(work => teamIds.Contains(work.TeamId)));

        // A Feature sized by its Portfolio's default carries made-up work for Teams that never had any,
        // so it is left out explicitly rather than trusted to show this Team a share of zero. The state
        // goes into the same query because every match is loaded whole.
        public IReadOnlyList<Feature> FeaturesWithRealWorkForTeam(int teamId, StateCategories? onlyIn)
            => WholeFeaturesWhere(f =>
                (onlyIn == null || f.StateCategory == onlyIn) &&
                !f.IsUsingDefaultFeatureSize &&
                f.FeatureWork.Any(fw => fw.TeamId == teamId && fw.TotalWorkItems > 0));

        public IReadOnlyList<Feature> DoneFeaturesOfPortfolio(int portfolioId)
            => WholeFeaturesOfUpperUnit(portfolioId, f => f.StateCategory == StateCategories.Done);

        public IReadOnlyList<Feature> DoingOrDoneFeaturesOfPortfolio(int portfolioId)
            => WholeFeaturesOfUpperUnit(portfolioId, f => f.StateCategory == StateCategories.Doing || f.StateCategory == StateCategories.Done);

        public IReadOnlyList<Feature> ToDoOrDoingFeaturesOfPortfolio(int portfolioId)
            => WholeFeaturesOfUpperUnit(portfolioId, f => f.StateCategory == StateCategories.ToDo || f.StateCategory == StateCategories.Doing);

        public IReadOnlyList<Feature> ToDoDoingOrDoneFeaturesOfPortfolio(int portfolioId)
            => WholeFeaturesOfUpperUnit(portfolioId, f =>
                f.StateCategory == StateCategories.Done ||
                f.StateCategory == StateCategories.ToDo ||
                f.StateCategory == StateCategories.Doing);

        public IReadOnlyList<Feature> EveryFeatureOfPortfolio(int portfolioId)
            => WholeFeaturesOfUpperUnit(portfolioId, _ => true);

        private List<Feature> WholeFeaturesWhere(Expression<Func<Feature, bool>> predicate)
            => [.. GetAllByPredicate(predicate)];

        private List<Feature> WholeFeaturesOfUpperUnit(int upperUnitId, Expression<Func<Feature, bool>> alsoMatching)
            => [.. featureOrdering.Order(OfUpperUnit(GetFeatures(), upperUnitId).Where(alsoMatching).AsEnumerable())];

        public IReadOnlyList<Feature> FeaturesOfUpperUnit(int upperUnitId)
            => UntrackedListRead(OfUpperUnit(GetFeatures(), upperUnitId));

        public IReadOnlyList<Feature> FeaturesOfUpperUnitWithoutTheirUpperUnits(int upperUnitId)
            => UntrackedListRead(OfUpperUnit(FeaturesWithTheirWork(), upperUnitId));

        public IReadOnlyDictionary<int, IReadOnlyList<Feature>> FeaturesOfUpperUnits(IReadOnlyCollection<int> upperUnitIds)
        {
            if (upperUnitIds.Count == 0)
            {
                return new Dictionary<int, IReadOnlyList<Feature>>();
            }

            var held = UntrackedListRead(OfAnyUpperUnit(GetFeatures(), upperUnitIds));
            return upperUnitIds.Distinct().ToDictionary(
                upperUnitId => upperUnitId,
                upperUnitId => (IReadOnlyList<Feature>)[.. held.Where(feature => IsOfUpperUnit(feature, upperUnitId))]);
        }

        public IReadOnlyList<Feature> EveryFeatureClaimedBy(int upperUnitId)
            => [.. featureOrdering.Order(ClaimedBy(GetFeatures(), upperUnitId).AsEnumerable())];

        public IReadOnlyDictionary<string, int> ClaimedButHeldElsewhere(int upperUnitId)
            => ClaimedBy(Context.Features.AsNoTracking(), upperUnitId)
                .Where(feature => feature.HolderUnitId != null && feature.HolderUnitId != upperUnitId)
                .Select(feature => new { feature.ReferenceId, Holder = feature.HolderUnitId!.Value })
                .AsEnumerable()
                .ToDictionary(claim => claim.ReferenceId, claim => claim.Holder, StringComparer.Ordinal);

        // What an upper unit's query returned at its last refresh, whoever holds it.
        private static IQueryable<Feature> ClaimedBy(IQueryable<Feature> features, int upperUnitId)
            => features.Where(feature => feature.UpperUnits.Any(upperUnit => upperUnit.Id == upperUnitId));

        // Every read of the Features an upper unit has goes through these three: an upper unit has the Features it
        // holds, whichever other units' queries return them too.
        private static IQueryable<Feature> OfUpperUnit(IQueryable<Feature> features, int upperUnitId)
            => features.Where(feature => feature.HolderUnitId == upperUnitId);

        private static IQueryable<Feature> OfAnyUpperUnit(IQueryable<Feature> features, IReadOnlyCollection<int> upperUnitIds)
            => features.Where(feature => feature.HolderUnitId != null && upperUnitIds.Contains(feature.HolderUnitId.Value));

        private static bool IsOfUpperUnit(Feature feature, int upperUnitId)
            => feature.HolderUnitId == upperUnitId;

        public IReadOnlyList<Feature> FeaturesOfLeafUnit(int leafUnitId)
            => UntrackedListRead(GetFeatures().Where(feature => feature.FeatureWork.Any(work => work.TeamId == leafUnitId)));

        private List<Feature> UntrackedListRead(IQueryable<Feature> features)
            => [.. featureOrdering.Order(ReadAgainWhenChangedMeanwhile(features.AsNoTrackingWithIdentityResolution()))];

        // A Feature and its work come from separate statements. On Postgres a refresh can store new Features between
        // them, and the read then fails although nothing is wrong. Nothing is tracked here, so reading again is safe.
        private static List<Feature> ReadAgainWhenChangedMeanwhile(IQueryable<Feature> features, int readsLeft = MostReadsOfAList)
        {
            try
            {
                return [.. features];
            }
            catch (DbQueryConcurrencyException) when (readsLeft > 1)
            {
                return ReadAgainWhenChangedMeanwhile(features, readsLeft - 1);
            }
        }

        public IReadOnlyList<FeatureParent> ParentsOf(IReadOnlyCollection<string> referenceIds)
        {
            if (referenceIds.Count == 0)
            {
                return [];
            }

            var held = Context.Features
                .AsNoTracking()
                .Where(feature => referenceIds.Contains(feature.ReferenceId))
                .Select(feature => new { feature.ReferenceId, feature.Name, feature.Url, PortfolioIds = feature.UpperUnits.Select(portfolio => portfolio.Id).ToList() })
                .ToList();

            return [.. held
                .Select(parent => new FeatureParent(parent.ReferenceId, parent.Name, parent.Url ?? string.Empty, parent.PortfolioIds))];
        }

        public async Task<IReadOnlyCollection<string>> ReferencesHeldOn(LevelId level, IReadOnlyCollection<string> references, CancellationToken cancellationToken)
        {
            if (references.Count == 0)
            {
                return [];
            }

            return await Context.Features.AsNoTracking()
                .Where(feature => references.Contains(feature.ReferenceId) && feature.UpperUnits.Any(unit => unit.LevelId == level.Id))
                .Select(feature => feature.ReferenceId)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        public IReadOnlyList<Feature> FeaturesWithReferenceIds(IReadOnlyCollection<string> referenceIds)
        {
            if (referenceIds.Count == 0)
            {
                return [];
            }

            return WholeFeaturesWhere(feature => referenceIds.Contains(feature.ReferenceId));
        }

        public IReadOnlyList<Feature> FeaturesWithIds(IReadOnlyCollection<int> featureIds)
            => WholeFeaturesWhere(feature => featureIds.Contains(feature.Id));

        public Feature? FeatureWithReferenceId(string referenceId)
            => GetByPredicate(feature => feature.ReferenceId == referenceId);

        private IQueryable<Feature> GetFeatures() => FeaturesWithTheirWork().Include(f => f.UpperUnits);

        private IQueryable<Feature> FeaturesWithTheirWork()
        {
            // Split queries are configured globally for every relational provider (DatabaseConfigurator), so S8733's Cartesian explosion cannot occur.
#pragma warning disable S8733
            return Context.Features
                .Include(f => f.FeatureWork)
                .Include(f => f.DependsOnReferences);
#pragma warning restore S8733
        }
    }
}
