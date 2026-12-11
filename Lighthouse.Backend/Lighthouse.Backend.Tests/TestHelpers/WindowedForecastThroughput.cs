using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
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
        public static Mock<IForecastThroughput> AnswersTheWindowedThroughputLikeTheWindowFreeOne(this Mock<IForecastThroughput> forecastThroughput)
        {
            forecastThroughput
                .Setup(service => service.StatusOf(It.IsAny<Team>(), It.IsAny<Func<DateOnly, ForecastWindow>>(), It.IsAny<ThroughputFilterMode>()))
                .Returns((Team team, Func<DateOnly, ForecastWindow> _, ThroughputFilterMode mode) => forecastThroughput.Object.StatusOf(team, mode));
            return forecastThroughput;
        }
    }
}
