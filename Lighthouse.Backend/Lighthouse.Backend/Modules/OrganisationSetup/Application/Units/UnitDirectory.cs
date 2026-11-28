using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>
    /// Until units have a table of their own, the Teams are the units of the Team level and the Portfolios those of the
    /// Portfolio level, each numbered by its own id.
    /// </summary>
    public sealed class UnitDirectory(IRepository<Team> teamRepository, IRepository<Portfolio> portfolioRepository) : IUnitDirectory
    {
        private static readonly string TeamLevel = UnitId.ForTeam(0).Level;

        private static readonly string PortfolioLevel = UnitId.ForPortfolio(0).Level;

        public Task<IReadOnlyList<UnitView>> UnitsOn(string level, CancellationToken cancellationToken)
        {
            IEnumerable<UnitView> units = [];
            if (level == TeamLevel)
            {
                units = teamRepository.GetAll().Select(team => new UnitView(UnitId.ForTeam(team.Id), team.Name, team.WorkTrackingSystemConnectionId));
            }
            else if (level == PortfolioLevel)
            {
                units = portfolioRepository.GetAll().Select(portfolio => new UnitView(UnitId.ForPortfolio(portfolio.Id), portfolio.Name, portfolio.WorkTrackingSystemConnectionId));
            }

            return Task.FromResult<IReadOnlyList<UnitView>>([.. units.OrderBy(unit => unit.Id.Number)]);
        }
    }
}
