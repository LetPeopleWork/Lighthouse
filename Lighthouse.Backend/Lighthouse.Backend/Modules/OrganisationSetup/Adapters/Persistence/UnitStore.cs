using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    internal sealed class UnitStore(IRepository<Team> teams, IRepository<Portfolio> portfolios) : IUnitStore
    {
        public void Add(Team team) => teams.Add(team);

        public void Add(Portfolio portfolio) => portfolios.Add(portfolio);

        public void Update(Team team) => teams.Update(team);

        public void Update(Portfolio portfolio) => portfolios.Update(portfolio);

        public void Remove(UnitId unit)
        {
            if (unit.IsTeam)
            {
                teams.Remove(unit.Number);
            }
            else if (unit.IsPortfolio)
            {
                portfolios.Remove(unit.Number);
            }
            else
            {
                throw new InvalidOperationException($"Nothing was removed: the unit {unit.Number} names the level '{unit.Level}', which is neither '{UnitId.TeamLevel}' nor '{UnitId.PortfolioLevel}'. Name the unit with UnitId.ForTeam or UnitId.ForPortfolio.");
            }
        }

        // The Team and the Portfolio repository of a scope share one database context, so either one saves every change of the scope.
        public Task SaveChanges() => teams.Save();

        public void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity entity, Guid clientToken)
            => teams.ApplyConcurrencyTokenForEdit(entity, clientToken);
    }
}
