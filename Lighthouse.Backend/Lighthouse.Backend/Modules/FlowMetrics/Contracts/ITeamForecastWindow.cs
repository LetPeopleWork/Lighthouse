using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Contracts
{
    /// <summary>
    /// Which days a Team's forecasts draw from.
    /// </summary>
    public interface ITeamForecastWindow
    {
        ThroughputSettings DaysOn(DateOnly day, Team team);

        /// <summary>How many days the window looks back as it moves with the calendar, or null when the Team fixed its dates.</summary>
        int? RollingDaysOf(Team team);
    }
}
