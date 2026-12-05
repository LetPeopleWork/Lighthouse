using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Lighthouse.Backend.Services.Implementation.Repositories
{
    public class FeatureRepository : RepositoryBase<Feature>, IFeatureRepository
    {
        private readonly IFeatureOrdering featureOrdering;

        public FeatureRepository(LighthouseAppContext context, IFeatureOrdering featureOrdering, ILogger<FeatureRepository> logger) : base(context, (context) => context.Features, logger)
        {
            this.featureOrdering = featureOrdering;
        }

        public IReadOnlyList<Feature> GetAllWithoutForecasts()
        {
            return [.. featureOrdering.Order(GetFeatures(withForecasts: false).ToList())];
        }

        public override IEnumerable<Feature> GetAll()
        {
            return featureOrdering.Order(GetFeatures().ToList());
        }

        /// <summary>
        /// A plain update rather than a compare-and-set: a forecast rewritten by another run in the
        /// meantime is newer still, so reading it as current at this moment is true of it as well.
        /// </summary>
        public async Task ConfirmForecastsAsOf(IReadOnlyCollection<int> featureIds, DateTime confirmedAt, CancellationToken cancellationToken)
        {
            await Context.Set<WhenForecast>()
                .Where(forecast => featureIds.Contains(forecast.FeatureId) && forecast.CreationTime < confirmedAt)
                .ExecuteUpdateAsync(setters => setters.SetProperty(forecast => forecast.CreationTime, confirmedAt), cancellationToken);

            await Context.Set<StartForecast>()
                .Where(forecast => featureIds.Contains(forecast.FeatureId) && forecast.CreationTime < confirmedAt)
                .ExecuteUpdateAsync(setters => setters.SetProperty(forecast => forecast.CreationTime, confirmedAt), cancellationToken);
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
            => Context.Features
                .Where(feature => feature.ClosedDate != null && feature.Portfolios.Any(owner => owner.Id == portfolioId))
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
        {
            // Split queries are configured globally for every relational provider (DatabaseConfigurator), so S8733's Cartesian explosion cannot occur.
#pragma warning disable S8733
            var features = Context.Features
                .AsNoTrackingWithIdentityResolution()
                .Include(f => f.Portfolios)
                .Include(f => f.FeatureWork).ThenInclude(rw => rw.Team)
                .Include(f => f.Forecasts)
                .Include(f => f.DependsOnReferences)
                .ToList();
#pragma warning restore S8733

            return featureOrdering.Order(features).ToList();
        }

        public IReadOnlyList<Feature> FeaturesWorkedOnBy(IReadOnlyCollection<int> teamIds)
        {
            // Split queries are configured globally for every relational provider (DatabaseConfigurator), so S8733's Cartesian explosion cannot occur.
#pragma warning disable S8733
            var features = Context.Features
                .Where(feature => feature.FeatureWork.Any(work => teamIds.Contains(work.TeamId)))
                .Include(f => f.Portfolios)
                .Include(f => f.FeatureWork).ThenInclude(rw => rw.Team)
                .Include(f => f.Forecasts)
                .Include(f => f.StartForecasts)
                .Include(f => f.DependsOnReferences)
                .ToList();
#pragma warning restore S8733

            return featureOrdering.Order(features).ToList();
        }

        // A Feature sized by its Portfolio's default carries made-up work for Teams that never had any,
        // so it is left out explicitly rather than trusted to show this Team a share of zero. The state
        // goes into the same query because every match is loaded whole, forecasts included.
        public IReadOnlyList<Feature> FeaturesWithRealWorkForTeam(int teamId, StateCategories? onlyIn)
            => WholeFeaturesWhere(f =>
                (onlyIn == null || f.StateCategory == onlyIn) &&
                !f.IsUsingDefaultFeatureSize &&
                f.FeatureWork.Any(fw => fw.TeamId == teamId && fw.TotalWorkItems > 0));

        public IReadOnlyList<Feature> DoneFeaturesOfPortfolio(int portfolioId)
            => WholeFeaturesWhere(f =>
                f.Portfolios.Any(p => p.Id == portfolioId) &&
                f.StateCategory == StateCategories.Done);

        public IReadOnlyList<Feature> DoingOrDoneFeaturesOfPortfolio(int portfolioId)
            => WholeFeaturesWhere(f =>
                f.Portfolios.Any(p => p.Id == portfolioId) &&
                (f.StateCategory == StateCategories.Doing || f.StateCategory == StateCategories.Done));

        public IReadOnlyList<Feature> ToDoOrDoingFeaturesOfPortfolio(int portfolioId)
            => WholeFeaturesWhere(f =>
                f.Portfolios.Any(p => p.Id == portfolioId) &&
                (f.StateCategory == StateCategories.ToDo || f.StateCategory == StateCategories.Doing));

        public IReadOnlyList<Feature> ToDoDoingOrDoneFeaturesOfPortfolio(int portfolioId)
            => WholeFeaturesWhere(f =>
                f.Portfolios.Any(p => p.Id == portfolioId) &&
                (f.StateCategory == StateCategories.Done ||
                 f.StateCategory == StateCategories.ToDo ||
                 f.StateCategory == StateCategories.Doing));

        public IReadOnlyList<Feature> EveryFeatureOfPortfolio(int portfolioId)
            => WholeFeaturesWhere(f => f.Portfolios.Any(p => p.Id == portfolioId));

        private List<Feature> WholeFeaturesWhere(Expression<Func<Feature, bool>> predicate)
            => [.. GetAllByPredicate(predicate)];

        private List<Feature> FeaturesWhereWithoutForecasts(Expression<Func<Feature, bool>> predicate)
            => [.. featureOrdering.Order(GetFeatures(withForecasts: false).Where(predicate).AsEnumerable())];

        public IReadOnlyList<Feature> FeaturesWithRealWorkForTeamWithoutForecasts(int teamId, StateCategories? onlyIn)
            => FeaturesWhereWithoutForecasts(f =>
                (onlyIn == null || f.StateCategory == onlyIn) &&
                !f.IsUsingDefaultFeatureSize &&
                f.FeatureWork.Any(fw => fw.TeamId == teamId && fw.TotalWorkItems > 0));

        public IReadOnlyList<Feature> DoneFeaturesOfPortfolioWithoutForecasts(int portfolioId)
            => FeaturesWhereWithoutForecasts(f =>
                f.Portfolios.Any(p => p.Id == portfolioId) &&
                f.StateCategory == StateCategories.Done);

        public IReadOnlyList<Feature> DoingOrDoneFeaturesOfPortfolioWithoutForecasts(int portfolioId)
            => FeaturesWhereWithoutForecasts(f =>
                f.Portfolios.Any(p => p.Id == portfolioId) &&
                (f.StateCategory == StateCategories.Doing || f.StateCategory == StateCategories.Done));

        public IReadOnlyList<Feature> ToDoOrDoingFeaturesOfPortfolioWithoutForecasts(int portfolioId)
            => FeaturesWhereWithoutForecasts(f =>
                f.Portfolios.Any(p => p.Id == portfolioId) &&
                (f.StateCategory == StateCategories.ToDo || f.StateCategory == StateCategories.Doing));

        public IReadOnlyList<Feature> ToDoDoingOrDoneFeaturesOfPortfolioWithoutForecasts(int portfolioId)
            => FeaturesWhereWithoutForecasts(f =>
                f.Portfolios.Any(p => p.Id == portfolioId) &&
                (f.StateCategory == StateCategories.Done ||
                 f.StateCategory == StateCategories.ToDo ||
                 f.StateCategory == StateCategories.Doing));

        public IReadOnlyList<Feature> EveryFeatureOfPortfolioWithoutForecasts(int portfolioId)
            => FeaturesWhereWithoutForecasts(f => f.Portfolios.Any(p => p.Id == portfolioId));

        public IReadOnlyList<Feature> FeaturesWithIdsWithoutForecasts(IReadOnlyCollection<int> featureIds)
            => FeaturesWhereWithoutForecasts(feature => featureIds.Contains(feature.Id));

        public IReadOnlyList<Feature> FeaturesOfPortfolio(int portfolioId)
            => ListRead(Context.Features.Where(feature => feature.Portfolios.Any(portfolio => portfolio.Id == portfolioId)));

        public IReadOnlyList<Feature> FeaturesOfTeam(int teamId)
            => ListRead(Context.Features.Where(feature => feature.FeatureWork.Any(work => work.TeamId == teamId)));

        public IReadOnlyList<Feature> FeaturesOfPortfolioWithoutForecasts(int portfolioId)
            => ListRead(Context.Features.Where(feature => feature.Portfolios.Any(portfolio => portfolio.Id == portfolioId)), withForecasts: false);

        public IReadOnlyList<Feature> FeaturesOfTeamWithoutForecasts(int teamId)
            => ListRead(Context.Features.Where(feature => feature.FeatureWork.Any(work => work.TeamId == teamId)), withForecasts: false);

        private List<Feature> ListRead(IQueryable<Feature> owned, bool withForecasts = true)
        {
            // Split queries are configured globally for every relational provider (DatabaseConfigurator), so S8733's Cartesian explosion cannot occur.
#pragma warning disable S8733
            IQueryable<Feature> read = owned
                .AsNoTrackingWithIdentityResolution()
                .Include(f => f.Portfolios)
                .Include(f => f.FeatureWork).ThenInclude(rw => rw.Team);

            IQueryable<Feature> withItsForecasts = withForecasts
                ? read
                    .Include(f => f.Forecasts).ThenInclude(f => f.SimulationResults)
                    .Include(f => f.StartForecasts.Where(start => start.TeamId == null)).ThenInclude(f => f.SimulationResults)
                : read;

            var features = withItsForecasts
                .Include(f => f.DependsOnReferences)
                .ToList();
#pragma warning restore S8733

            return featureOrdering.Order(features).ToList();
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
                .Select(feature => new { feature.ReferenceId, feature.Name, feature.Url, PortfolioIds = feature.Portfolios.Select(portfolio => portfolio.Id).ToList() })
                .ToList();

            return [.. held
                .Select(parent => new FeatureParent(parent.ReferenceId, parent.Name, parent.Url ?? string.Empty, parent.PortfolioIds))];
        }

        public IReadOnlyList<Feature> FeaturesWithReferenceIds(IReadOnlyCollection<string> referenceIds)
        {
            if (referenceIds.Count == 0)
            {
                return [];
            }

            return WholeFeaturesWhere(feature => referenceIds.Contains(feature.ReferenceId));
        }

        public IReadOnlyList<Feature> FeaturesWithReferenceIdsWithoutForecasts(IReadOnlyCollection<string> referenceIds)
        {
            if (referenceIds.Count == 0)
            {
                return [];
            }

            return FeaturesWhereWithoutForecasts(feature => referenceIds.Contains(feature.ReferenceId));
        }

        public IReadOnlyList<Feature> FeaturesWithIds(IReadOnlyCollection<int> featureIds)
            => WholeFeaturesWhere(feature => featureIds.Contains(feature.Id));

        public Feature? FeatureWithReferenceId(string referenceId)
            => GetByPredicate(feature => feature.ReferenceId == referenceId);

        private IQueryable<Feature> GetFeatures(bool withForecasts = true)
        {
            // Split queries are configured globally for every relational provider (DatabaseConfigurator), so S8733's Cartesian explosion cannot occur.
#pragma warning disable S8733
            IQueryable<Feature> read = Context.Features
                .Include(f => f.Portfolios)
                .Include(f => f.FeatureWork).ThenInclude(rw => rw.Team);

            // The reads that ask the forecast port for the rows leave them out here, so each row is read once.
            IQueryable<Feature> withItsForecasts = withForecasts
                ? read
                    .Include(f => f.Forecasts).ThenInclude(f => f.SimulationResults)
                    // Loaded beside Forecasts rather than left to lazy loading, which is off: a Feature read
                    // through here without this reports no start dates at all, everywhere in the product,
                    // while any test holding the entity in the change tracker still sees them.
                    .Include(f => f.StartForecasts).ThenInclude(f => f.SimulationResults)
                : read;

            return withItsForecasts.Include(f => f.DependsOnReferences);
#pragma warning restore S8733
        }
    }
}
