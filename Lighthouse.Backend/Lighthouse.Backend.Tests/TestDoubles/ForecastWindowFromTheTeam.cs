using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>Answers every Team's forecast window with the values of its own columns.</summary>
    public sealed class ForecastWindowFromTheTeam : ITeamForecastWindow
    {
        public ThroughputSettings DaysOn(DateOnly day, Team team) => team.GetThroughputSettings(day);

        public int? RollingDaysOf(Team team) => team.UseFixedDatesForThroughput ? null : team.ThroughputHistory;
    }
}
