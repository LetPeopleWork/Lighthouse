using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Builds the metrics services for a test that needs no container. A test names only the collaborators it is
    /// about; every other one answers with nothing: no items, no blackout days, no filter, no forecast. Each service
    /// it builds remembers its metrics in a cache of its own, so no test is served what another one asked for.
    /// </summary>
    public sealed class MetricsServiceBuilder
    {
        public IWorkItemRepository WorkItems { get; init; } = Mock.Of<IWorkItemRepository>();

        public IWorkItemStateTransitionRepository WorkItemTransitions { get; init; } = Mock.Of<IWorkItemStateTransitionRepository>();

        public IFeatureRepository Features { get; init; } = Mock.Of<IFeatureRepository>();

        public IFeatureStateTransitionRepository FeatureTransitions { get; init; } = Mock.Of<IFeatureStateTransitionRepository>();

        public IBlackoutPeriodService BlackoutPeriods { get; init; } = NoBlackoutPeriods();

        public IThroughputFilter ThroughputFilter { get; init; } = new ThroughputFilterThatKeepsEverything();

        public IHowManyForecaster Forecaster { get; init; } = Mock.Of<IHowManyForecaster>();

        public ILighthouseClock Clock { get; init; } = TestToday.Clock;

        public TeamMetricsService ForLeafUnits()
            => new(
                Mock.Of<ILogger<TeamMetricsService>>(),
                WorkItems,
                Features,
                RefreshSettingsOfEveryLevel(),
                ACacheAndTheForecaster(),
                BlackoutPeriods,
                ThroughputFilter,
                new ForecastWindowFromTheTeam(),
                WorkItemTransitions,
                Clock);

        public UpperUnitMetricsService ForUpperUnits()
            => new(
                Mock.Of<ILogger<UpperUnitMetricsService>>(),
                Features,
                RefreshSettingsOfEveryLevel(),
                ACacheAndTheForecaster(),
                BlackoutPeriods,
                FeatureTransitions,
                Clock,
                ItemSizesWithoutLevels.Read());

        /// <summary>The forecaster of the product, asking the given forecast service.</summary>
        public static IHowManyForecaster TheForecasterAsking(IForecastService forecasts)
        {
            var services = new Mock<IServiceProvider>();
            services.Setup(provider => provider.GetService(typeof(IForecastService))).Returns(forecasts);

            return new ForecastingAnswersToFlowMetrics(services.Object, LeafCapacityFromTheTeam.OfNoTeam);
        }

        public static IBlackoutPeriodService NoBlackoutPeriods()
        {
            var blackoutPeriods = new Mock<IBlackoutPeriodService>();
            blackoutPeriods.Setup(calendar => calendar.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);

            return blackoutPeriods.Object;
        }

        private static IAppSettingService RefreshSettingsOfEveryLevel()
        {
            var settings = new Mock<IAppSettingService>();
            settings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 1 });
            settings.Setup(service => service.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 30 });

            return settings.Object;
        }

        private IServiceProvider ACacheAndTheForecaster()
        {
            var services = new Mock<IServiceProvider>();
            services.Setup(provider => provider.GetService(typeof(Cache<string, object>))).Returns(new Cache<string, object>());
            services.Setup(provider => provider.GetService(typeof(IHowManyForecaster))).Returns(Forecaster);

            return services.Object;
        }
    }
}
