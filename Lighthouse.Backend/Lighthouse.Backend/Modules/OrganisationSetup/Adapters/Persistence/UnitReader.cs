using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class UnitReader(TeamRepository teams, PortfolioRepository portfolios, IOrganisationStructureQuery structureQuery) : IUnitReader
    {
        private readonly IOrganisationStructureQuery structureQuery = structureQuery ?? throw new ArgumentNullException(nameof(structureQuery), "A unit reader asks the structure for the level above a unit, so it is built with the structure query. Register IOrganisationStructureQuery next to it.");

        public async Task<LevelAboveUnit> LevelAboveUnit(int upperUnitId, CancellationToken cancellationToken)
        {
            if (portfolios.GetById(upperUnitId) is not { } unit)
            {
                return new Contracts.LevelAboveUnit.UnitNotFound();
            }

            var structure = await structureQuery.Structure(cancellationToken);

            return structure.LevelAbove(LevelId.Of(unit)) is { } above
                ? new Contracts.LevelAboveUnit.Level(above)
                : new Contracts.LevelAboveUnit.NoLevelAbove();
        }

        public Team? FindTeam(int teamId) => teams.GetById(teamId);

        public Portfolio? FindPortfolio(int portfolioId) => portfolios.GetById(portfolioId);

        public IReadOnlyList<Team> AllTeams() => [.. teams.GetAll()];

        public IReadOnlyList<Portfolio> AllPortfolios() => [.. portfolios.GetAll()];

        public bool Exists(UnitId unit)
            => unit.IsTeam ? teams.Exists(unit.Number) : unit.IsUpper && portfolios.ExistsOn(unit.Level, unit.Number);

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

        public int UnitCountOn(LevelId level, int connectionId) => teams.CountOn(level, connectionId) + portfolios.CountOn(level, connectionId);

        public IReadOnlyList<UnitNameAndCutoff> AllUnitNamesAndCutoffs() => [.. teams.NamesAndCutoffs(), .. portfolios.NamesAndCutoffs()];

        public UnitNames NamesOf(IReadOnlyCollection<int> teamIds) => teams.NamesOf(teamIds);

        public IReadOnlyList<Unit> AllUnits() => [.. teams.AllWithoutIncludes(), .. portfolios.AllWithoutIncludes()];
    }
}
