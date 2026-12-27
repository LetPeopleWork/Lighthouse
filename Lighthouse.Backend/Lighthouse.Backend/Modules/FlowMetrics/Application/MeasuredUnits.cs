using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The unit whose metrics are asked for, with the connection it is stored on. Null when the unit is gone, or its
    /// connection is, which takes the unit with it.
    /// </summary>
    public class MeasuredUnits(IUnitReader units, IConnectionReader connections)
    {
        public UnitOnItsConnection? Find(UnitId unit)
        {
            if (unit.Level == LevelId.Team)
            {
                return units.FindTeam(unit.Number) is { } leafUnit && ConnectionOf(leafUnit) is { } connection
                    ? new TeamOnItsConnection(leafUnit, connection)
                    : null;
            }

            return FindUpperUnitOnAnyLevel(unit.Number) is { } upperUnit && LevelId.Of(upperUnit.Unit) == unit.Level
                ? upperUnit
                : null;
        }

        /// <summary>For a caller whose address names an upper unit by its number alone, without its level.</summary>
        public UnitOnItsConnection? FindUpperUnitOnAnyLevel(int number)
            => units.FindUpperUnit(number) is { } upperUnit && ConnectionOf(upperUnit) is { } connection
                ? new PortfolioOnItsConnection(upperUnit, connection)
                : null;

        private WorkTrackingSystemConnection? ConnectionOf(Unit unit) => connections.Find(unit.WorkTrackingSystemConnectionId);
    }
}
