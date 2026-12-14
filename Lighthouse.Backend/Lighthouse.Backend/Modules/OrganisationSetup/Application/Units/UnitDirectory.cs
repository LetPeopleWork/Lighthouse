using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>
    /// The Teams are the units of the leaf level; every upper unit is listed on the level it was created on.
    /// </summary>
    public sealed class UnitDirectory(IUnitReader unitReader) : IUnitDirectory
    {
        public Task<IReadOnlyList<UnitView>> UnitsOn(LevelId level, CancellationToken cancellationToken)
        {
            var units = level == LevelId.Team
                ? unitReader.AllTeams().Select(team => new UnitView(UnitId.ForTeam(team.Id), team.Name, team.WorkTrackingSystemConnectionId))
                : unitReader.AllPortfolios()
                    .Where(upperUnit => LevelId.Of(upperUnit) == level)
                    .Select(upperUnit => new UnitView(UnitId.Of(upperUnit), upperUnit.Name, upperUnit.WorkTrackingSystemConnectionId));

            return Task.FromResult<IReadOnlyList<UnitView>>([.. units.OrderBy(unit => unit.Id.Number)]);
        }
    }
}
