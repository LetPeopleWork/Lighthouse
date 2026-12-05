using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class UnitReader(TeamRepository teams, PortfolioRepository portfolios) : IUnitReader
    {
        public Team? FindTeam(int teamId) => teams.GetById(teamId);

        public Portfolio? FindPortfolio(int portfolioId) => portfolios.GetById(portfolioId);

        public Portfolio? FindPortfolioWithoutForecasts(int portfolioId) => portfolios.GetByIdWithoutForecasts(portfolioId);

        public IReadOnlyList<Team> AllTeams() => [.. teams.GetAll()];

        public IReadOnlyList<Portfolio> AllPortfolios() => [.. portfolios.GetAll()];

        public bool Exists(UnitId unit)
            => unit.IsTeam ? teams.Exists(unit.Number) : unit.IsPortfolio && portfolios.Exists(unit.Number);

        public IReadOnlyList<Team> TeamsStoredOnConnection(int connectionId) => teams.StoredOnConnection(connectionId);

        public IReadOnlyList<Portfolio> PortfoliosStoredOnConnection(int connectionId) => portfolios.StoredOnConnection(connectionId);

        public IReadOnlyList<UnitOwnedFields> TeamOwnershipOnConnection(int connectionId) => teams.OwnedFieldsOnConnection(connectionId);

        public IReadOnlyList<UnitOwnedFields> PortfolioOwnershipOnConnection(int connectionId) => portfolios.OwnedFieldsOnConnection(connectionId);

        public bool AnyOnConnection(int connectionId)
            => teams.AnyOnConnection(connectionId) || portfolios.AnyOnConnection(connectionId);

        public int TeamCount() => teams.Count();

        public int PortfolioCount() => portfolios.Count();

        public IReadOnlyDictionary<int, int> TeamCountsByConnection() => teams.CountsByConnection();

        public IReadOnlyDictionary<int, int> PortfolioCountsByConnection() => portfolios.CountsByConnection();

        public IReadOnlyList<UnitNameAndCutoff> AllUnitNamesAndCutoffs() => [.. teams.NamesAndCutoffs(), .. portfolios.NamesAndCutoffs()];

        public IReadOnlyList<WorkTrackingSystemOptionsOwner> AllUnits() => [.. teams.AllWithoutIncludes(), .. portfolios.AllWithoutIncludes()];
    }
}
