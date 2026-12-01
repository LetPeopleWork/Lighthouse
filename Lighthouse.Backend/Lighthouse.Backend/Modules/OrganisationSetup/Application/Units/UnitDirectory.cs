using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>
    /// Until units have a table of their own, the Teams are the units of the Team level and the Portfolios those of the
    /// Portfolio level, each numbered by its own id.
    /// </summary>
    public sealed class UnitDirectory(IUnitReader unitReader) : IUnitDirectory
    {
        public Task<IReadOnlyList<UnitView>> UnitsOn(string level, CancellationToken cancellationToken)
        {
            IEnumerable<UnitView> units = [];
            if (level == UnitId.TeamLevel)
            {
                units = unitReader.AllTeams().Select(team => new UnitView(UnitId.ForTeam(team.Id), team.Name, team.WorkTrackingSystemConnectionId));
            }
            else if (level == UnitId.PortfolioLevel)
            {
                units = unitReader.AllPortfolios().Select(portfolio => new UnitView(UnitId.ForPortfolio(portfolio.Id), portfolio.Name, portfolio.WorkTrackingSystemConnectionId));
            }

            return Task.FromResult<IReadOnlyList<UnitView>>([.. units.OrderBy(unit => unit.Id.Number)]);
        }
    }
}
