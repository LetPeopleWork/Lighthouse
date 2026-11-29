using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// The forecast asks for a Team's throughput through the overload that takes the Team's throughput window, while
    /// many fixtures set up each Team's throughput on the overload without it. This answers the windowed call with
    /// whatever the window-free set-up answers, so a fixture still sets up each Team's throughput once.
    /// </summary>
    public static class WindowedForecastThroughput
    {
        public static Mock<ITeamMetricsService> AnswersTheWindowedThroughputLikeTheWindowFreeOne(this Mock<ITeamMetricsService> teamMetrics)
        {
            teamMetrics
                .Setup(service => service.GetForecastThroughputStatus(It.IsAny<Team>(), It.IsAny<Func<DateOnly, ThroughputSettings>>(), It.IsAny<string?>(), It.IsAny<ThroughputFilterMode>()))
                .Returns((Team team, Func<DateOnly, ThroughputSettings> _, string? _, ThroughputFilterMode mode) => teamMetrics.Object.GetForecastThroughputStatus(team, mode));
            return teamMetrics;
        }
    }
}
