using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Tests.API;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>
    /// A forecast asked for again on the same day has to read the same, and another day has to draw afresh.
    /// </summary>
    public class DrawStreamFactoryTest
    {
        private static readonly int[] AnUnevenWeek = [3, 0, 1, 2, 0, 4, 1];

        private static readonly DateTimeOffset Morning = new(2026, 10, 18, 6, 0, 0, TimeSpan.Zero);

        private static readonly DateTimeOffset LateEvening = new(2026, 10, 18, 21, 59, 0, TimeSpan.Zero);

        private static readonly DateTimeOffset AlreadyTomorrowInZurich = new(2026, 10, 18, 22, 1, 0, TimeSpan.Zero);

        [Test]
        public void HowMany_AskedAgainLaterThatDay_ReadsTheSame()
        {
            Assert.That(HowManyAt(LateEvening), Is.EqualTo(HowManyAt(Morning)));
        }

        [Test]
        public void HowMany_AskedOnceTheInstancesDayHasTurned_DrawsAfresh()
        {
            Assert.That(HowManyAt(AlreadyTomorrowInZurich), Is.Not.EqualTo(HowManyAt(LateEvening)));
        }

        private static Dictionary<int, int> HowManyAt(DateTimeOffset now)
        {
            var clock = new FakeLighthouseClock(now, TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich"));
            var subject = new ForecastService(
                Mock.Of<ILeafCapacityStore>(),
                Mock.Of<ILogger<ForecastService>>(),
                Mock.Of<ILeafUnitCreatedItems>(),
                Mock.Of<IForecastThroughput>(),
                Mock.Of<IFeatureRepository>(),
                Mock.Of<IItemForecastStore>(),
                Mock.Of<IForecastInputFingerprintStore>(),
                Mock.Of<IWhatTheForecastWaitsFor>(),
                new ForecastSimulation(new DrawStreamFactory(clock), ForecastSimulationLimits.Default),
                TimeProvider.System,
                Mock.Of<IUnitReader>());

            return new Dictionary<int, int>(subject.HowMany(RunChartDataGenerator.GenerateThroughput(AnUnevenWeek), 30).SimulationResult);
        }
    }
}
