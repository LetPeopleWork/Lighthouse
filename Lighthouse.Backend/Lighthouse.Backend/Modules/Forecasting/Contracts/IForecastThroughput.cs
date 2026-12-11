using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>What a Team's forecasts draw from: the throughput of its forecast window, with its filter rules applied.</summary>
    public interface IForecastThroughput
    {
        ForecastThroughputStatus StatusOf(Team team, ThroughputFilterMode mode);

        /// <summary>For a caller that has read the Team's window and rules already; the window is placed on the instance's calendar day.</summary>
        ForecastThroughputStatus StatusOf(Team team, Func<DateOnly, ForecastWindow> windowOn, ThroughputFilterMode mode);
    }
}
