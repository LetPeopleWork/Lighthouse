﻿using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Services.Implementation.Repositories
{
    public class PortfolioRepository(LighthouseAppContext context, ILogger<PortfolioRepository> logger)
        : RepositoryBase<Portfolio>(context, (context) => context.Portfolios, logger), IPortfolioRepository
    {
        public IReadOnlyCollection<int> GetPortfolioIdsForTeam(int teamId)
        {
            return GetPortfolioIdsForTeams([teamId]);
        }

        public IReadOnlyList<int> AllIds()
        {
            return Context.Portfolios
                .Select(portfolio => portfolio.Id)
                .ToList();
        }

        public IReadOnlyCollection<int> TeamIdsOf(int portfolioId)
        {
            return Context.Features
                .Where(feature => feature.Portfolios.Any(portfolio => portfolio.Id == portfolioId))
                .SelectMany(feature => feature.FeatureWork)
                .Select(work => work.TeamId)
                .Distinct()
                .ToList();
        }

        public int FeatureCountOf(int portfolioId)
        {
            return Context.Features.Count(feature => feature.Portfolios.Any(portfolio => portfolio.Id == portfolioId));
        }

        public IReadOnlyCollection<int> GetPortfolioIdsForTeams(IReadOnlyCollection<int> teamIds)
        {
            return Context.Features
                .Where(feature => feature.FeatureWork.Any(work => teamIds.Contains(work.TeamId)))
                .SelectMany(feature => feature.Portfolios)
                .Select(portfolio => portfolio.Id)
                .Distinct()
                .ToList();
        }

        public override IEnumerable<Portfolio> GetAll()
        {
            return GetAllProjectsWithIncludes()
                .ToList();
        }

        public override Portfolio? GetById(int id)
        {
            logger.LogDebug("Get Project by Id. Id: {Id}", id);

            return GetAllProjectsWithIncludes()
                .SingleOrDefault(x => x.Id == id);
        }

        public IReadOnlyList<Portfolio> AllWithoutForecasts()
        {
            return PortfoliosWithoutForecasts().ToList();
        }

        public Portfolio? OneWithoutForecasts(int id)
        {
            return PortfoliosWithoutForecasts().SingleOrDefault(portfolio => portfolio.Id == id);
        }

        public override void Remove(int id)
        {
            logger.LogInformation("Removing Project with {Id}", id);
            var itemToRemove = Context.Portfolios
                .Include(p => p.Features)
                .SingleOrDefault(p => p.Id == id);

            if (itemToRemove != null)
            {
                Context.Portfolios.Remove(itemToRemove);
            }
        }

        public virtual IReadOnlyList<Portfolio> StoredOnConnection(int connectionId)
            => [.. OnConnection(connectionId)
                .AsNoTracking()
                .Include(portfolio => portfolio.WorkTrackingSystemConnection.AdditionalFieldDefinitions)];

        public virtual IReadOnlyList<UnitOwnedFields> OwnedFieldsOnConnection(int connectionId)
            => [.. OnConnection(connectionId)
                .OrderBy(portfolio => portfolio.Id)
                .Select(portfolio => new
                {
                    portfolio.Name,
                    portfolio.ParentSources,
                    portfolio.OwnDependencyOverrideAdditionalFieldDefinitionId,
                    portfolio.OwnSizeEstimateAdditionalFieldDefinitionId,
                    portfolio.OwnFeatureOwnerAdditionalFieldDefinitionId,
                    portfolio.OwnEstimationAdditionalFieldDefinitionId,
                })
                .AsEnumerable()
                .Select(portfolio => new UnitOwnedFields(portfolio.Name, [
                    .. portfolio.ParentSources?.AdditionalFieldIds() ?? [],
                    portfolio.OwnDependencyOverrideAdditionalFieldDefinitionId,
                    portfolio.OwnSizeEstimateAdditionalFieldDefinitionId,
                    portfolio.OwnFeatureOwnerAdditionalFieldDefinitionId,
                    portfolio.OwnEstimationAdditionalFieldDefinitionId,
                ]))];

        public virtual bool AnyOnConnection(int connectionId) => OnConnection(connectionId).Any();

        public virtual IReadOnlyDictionary<int, int> CountsByConnection()
            => GetAllByPredicate(_ => true)
                .GroupBy(portfolio => portfolio.WorkTrackingSystemConnectionId)
                .Select(group => new { ConnectionId = group.Key, Count = group.Count() })
                .ToDictionary(entry => entry.ConnectionId, entry => entry.Count);

        public virtual IReadOnlyList<UnitNameAndCutoff> NamesAndCutoffs()
            => [.. GetAllByPredicate(_ => true)
                .OrderBy(portfolio => portfolio.Id)
                .Select(portfolio => new UnitNameAndCutoff(UnitId.ForPortfolio(portfolio.Id), portfolio.Name, portfolio.DoneItemsCutoffDays))];

        public virtual IReadOnlyList<Portfolio> AllWithoutIncludes() => [.. GetAllByPredicate(_ => true)];

        private IQueryable<Portfolio> OnConnection(int connectionId)
            => GetAllByPredicate(portfolio => portfolio.WorkTrackingSystemConnectionId == connectionId);

        private IQueryable<Portfolio> PortfoliosWithoutForecasts()
        {
            // Split queries are configured globally for every relational provider (DatabaseConfigurator), so S8733's Cartesian explosion cannot occur.
#pragma warning disable S8733
            return Context.Portfolios
                .AsNoTrackingWithIdentityResolution()
                .Include(p => p.OwningTeam)
                .Include(p => p.Features).ThenInclude(f => f.FeatureWork).ThenInclude(rw => rw.Team.WorkTrackingSystemConnection.Options)
                .Include(p => p.WorkTrackingSystemConnection.Options)
                .Include(p => p.WorkTrackingSystemConnection.AdditionalFieldDefinitions);
#pragma warning restore S8733
        }

        private IQueryable<Portfolio> GetAllProjectsWithIncludes()
        {
            // Split queries are configured globally for every relational provider (DatabaseConfigurator), so S8733's Cartesian explosion cannot occur.
#pragma warning disable S8733
            return Context.Portfolios
                .Include(r => r.Features).ThenInclude(f => f.FeatureWork).ThenInclude(rw => rw.Team.WorkTrackingSystemConnection.Options)
                .Include(f => f.Features).ThenInclude(f => f.Forecasts).ThenInclude(f => f.SimulationResults)
                .Include(p => p.WorkTrackingSystemConnection.Options)
                .Include(p => p.WorkTrackingSystemConnection.AdditionalFieldDefinitions)
                .Include(p => p.WorkTrackingSystemConnection.WriteBackMappingDefinitions);
#pragma warning restore S8733
        }
    }
}
