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
        public IReadOnlyList<int> AllIds()
        {
            return Context.Portfolios
                .Select(portfolio => portfolio.Id)
                .ToList();
        }

        public int FeatureCountOf(int portfolioId)
        {
            return Context.Features.Count(feature => feature.UpperUnits.Any(portfolio => portfolio.Id == portfolioId));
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
                .SingleOrDefault(p => p.Id == id);

            if (itemToRemove != null)
            {
                Context.Portfolios.Remove(itemToRemove);
            }
        }

        public virtual IReadOnlyList<Portfolio> StoredOnConnection(int connectionId)
            => [.. OnConnection(connectionId)
                .AsNoTracking()];

        public virtual IReadOnlyList<UnitOwnedFields> OwnedFieldsOnConnection(int connectionId)
            => [.. OnConnection(connectionId)
                .AsNoTracking()
                .OrderBy(portfolio => portfolio.Id)
                .AsEnumerable()
                .Select(portfolio => new UnitOwnedFields(portfolio.Name, portfolio.OwnFieldIds()))];

        public virtual bool AnyOnConnection(int connectionId) => OnConnection(connectionId).Any();

        public virtual IReadOnlyList<ConnectionUnitCount> CountsByConnectionAndLevel()
            => [.. GetAllByPredicate(_ => true)
                .GroupBy(portfolio => new { portfolio.WorkTrackingSystemConnectionId, portfolio.LevelId })
                .Select(group => new ConnectionUnitCount(group.Key.WorkTrackingSystemConnectionId, group.Key.LevelId, group.Count()))];

        /// <summary>How many units stored on this connection sit on this level.</summary>
        public virtual int CountOn(LevelId level, int connectionId) => OnConnection(connectionId).Count(portfolio => portfolio.LevelId == level.Id);

        public virtual IReadOnlyList<UnitNameAndCutoff> NamesAndCutoffs()
            => [.. GetAllByPredicate(_ => true)
                .OrderBy(portfolio => portfolio.Id)
                .Select(portfolio => new { portfolio.LevelId, portfolio.Id, portfolio.Name, portfolio.DoneItemsCutoffDays })
                .AsEnumerable()
                .Select(row => new UnitNameAndCutoff(new UnitId(LevelId.FromNumber(row.LevelId), row.Id), row.Name, row.DoneItemsCutoffDays))];

        /// <summary>Whether an upper unit with this number sits on this level.</summary>
        public virtual bool ExistsOn(LevelId level, int number) => Exists(upperUnit => upperUnit.LevelId == level.Id && upperUnit.Id == number);

        public int Count() => GetAllByPredicate(_ => true).Count();

        public virtual IReadOnlyList<Portfolio> AllWithoutIncludes() => [.. GetAllByPredicate(_ => true)];

        private IQueryable<Portfolio> OnConnection(int connectionId)
            => GetAllByPredicate(portfolio => portfolio.WorkTrackingSystemConnectionId == connectionId);

        private IQueryable<Portfolio> PortfoliosWithoutForecasts()
        {
            return Context.Portfolios
                .AsNoTrackingWithIdentityResolution()
                .Include(p => p.OwningTeam);
        }
    }
}
