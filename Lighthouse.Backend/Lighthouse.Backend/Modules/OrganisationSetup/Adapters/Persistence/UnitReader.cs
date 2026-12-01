using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class UnitReader(IRepository<Team> teams, IRepository<Portfolio> portfolios) : IUnitReader
    {
        public Team? FindTeam(int teamId) => teams.GetById(teamId);

        public Portfolio? FindPortfolio(int portfolioId) => portfolios.GetById(portfolioId);

        public IReadOnlyList<Team> AllTeams() => [.. teams.GetAll()];

        public IReadOnlyList<Portfolio> AllPortfolios() => [.. portfolios.GetAll()];

        public bool Exists(UnitId unit)
            => unit.IsTeam ? teams.Exists(unit.Number) : unit.IsPortfolio && portfolios.Exists(unit.Number);

        public IReadOnlyList<Team> TeamsStoredOnConnection(int connectionId)
            => [.. teams.GetAllByPredicate(team => team.WorkTrackingSystemConnectionId == connectionId)
                .AsNoTracking()
                .Include(team => team.WorkTrackingSystemConnection.AdditionalFieldDefinitions)];

        public IReadOnlyList<Portfolio> PortfoliosStoredOnConnection(int connectionId)
            => [.. portfolios.GetAllByPredicate(portfolio => portfolio.WorkTrackingSystemConnectionId == connectionId)
                .AsNoTracking()
                .Include(portfolio => portfolio.WorkTrackingSystemConnection.AdditionalFieldDefinitions)];

        public IReadOnlyList<UnitOwnedFields> TeamOwnershipOnConnection(int connectionId)
            => [.. teams.GetAllByPredicate(team => team.WorkTrackingSystemConnectionId == connectionId)
                .OrderBy(team => team.Id)
                .Select(team => new { team.Name, team.ParentSources, team.OwnEstimationAdditionalFieldDefinitionId })
                .AsEnumerable()
                .Select(team => new UnitOwnedFields(team.Name, [.. team.ParentSources?.AdditionalFieldIds() ?? [], team.OwnEstimationAdditionalFieldDefinitionId]))];

        public IReadOnlyList<UnitOwnedFields> PortfolioOwnershipOnConnection(int connectionId)
            => [.. portfolios.GetAllByPredicate(portfolio => portfolio.WorkTrackingSystemConnectionId == connectionId)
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

        public bool AnyOnConnection(int connectionId)
            => teams.GetAllByPredicate(team => team.WorkTrackingSystemConnectionId == connectionId).Any()
                || portfolios.GetAllByPredicate(portfolio => portfolio.WorkTrackingSystemConnectionId == connectionId).Any();

        public IReadOnlyDictionary<int, int> TeamCountsByConnection() => CountByConnection(teams);

        public IReadOnlyDictionary<int, int> PortfolioCountsByConnection() => CountByConnection(portfolios);

        public IReadOnlyList<UnitNameAndCutoff> AllUnitNamesAndCutoffs()
            => [.. teams.GetAllByPredicate(_ => true)
                    .OrderBy(team => team.Id)
                    .Select(team => new UnitNameAndCutoff(UnitId.ForTeam(team.Id), team.Name, team.DoneItemsCutoffDays)),
                .. portfolios.GetAllByPredicate(_ => true)
                    .OrderBy(portfolio => portfolio.Id)
                    .Select(portfolio => new UnitNameAndCutoff(UnitId.ForPortfolio(portfolio.Id), portfolio.Name, portfolio.DoneItemsCutoffDays))];

        public IReadOnlyList<WorkTrackingSystemOptionsOwner> AllUnits()
            => [.. teams.GetAllByPredicate(_ => true).AsEnumerable<WorkTrackingSystemOptionsOwner>()
                .Concat(portfolios.GetAllByPredicate(_ => true).AsEnumerable<WorkTrackingSystemOptionsOwner>())];

        private static Dictionary<int, int> CountByConnection<TOwner>(IRepository<TOwner> repository) where TOwner : WorkTrackingSystemOptionsOwner
            => repository.GetAllByPredicate(_ => true)
                .GroupBy(owner => owner.WorkTrackingSystemConnectionId)
                .Select(group => new { ConnectionId = group.Key, Count = group.Count() })
                .ToDictionary(entry => entry.ConnectionId, entry => entry.Count);
    }
}
