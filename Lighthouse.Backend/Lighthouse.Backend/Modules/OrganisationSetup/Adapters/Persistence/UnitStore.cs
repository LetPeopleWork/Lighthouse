using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    internal sealed class UnitStore(IRepository<Team> teams, IRepository<Portfolio> portfolios) : IUnitStore
    {
        // The number is taken from the counter when the unit is added, in one statement of its own unless the save
        // already runs in a transaction: a refused insert leaves only a gap behind, and the unit's own insert can join
        // whatever transaction its caller opens, such as the compare-and-set of the level above.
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
                throw new InvalidOperationException($"Nothing was removed: the unit {unit.Number} names the level '{unit.Level}', which is neither '{LevelId.Team}' nor '{LevelId.Portfolio}'. Name the unit with UnitId.ForTeam or UnitId.ForPortfolio.");
            }
        }

        // The Team and the Portfolio repository of a scope share one database context, so either one saves every change of the scope.
        public Task SaveChanges() => teams.Save();

        public void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity entity, Guid clientToken)
            => teams.ApplyConcurrencyTokenForEdit(entity, clientToken);
    }
}
