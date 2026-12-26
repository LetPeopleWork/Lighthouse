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

        public UnitMetrics ForAnyUnit() => ForAnyUnitRememberedIn(CachesOfTheirOwn());

        public UnitSizeMetrics ForSizes() => SizesRememberedIn(CachesOfTheirOwn());

        public SleRisk ForSleRisk() => SleRiskRememberedIn(CachesOfTheirOwn());

        public WorkOnFeatures ForWorkOnFeatures() => WorkOnFeaturesRememberedIn(CachesOfTheirOwn());

        public LeafUnitCreatedItems ForCreatedItems() => CreatedItemsRememberedIn(CachesOfTheirOwn());

        public LeafUnitThroughputMetrics ForThroughputOfLeafUnits()
        {
            var caches = CachesOfTheirOwn();

            return new LeafUnitThroughputMetrics(
                Mock.Of<ILogger<LeafUnitThroughputMetrics>>(),
                ThroughputRememberedIn(caches),
                Forecaster,
                caches,
                Clock);
        }

        public UnitThroughput ForThroughput() => ThroughputRememberedIn(CachesOfTheirOwn());

        /// <summary>Every answer about a unit over one memory, for a test that asks several of them about the same items.</summary>
        public UnitAnswers OverOneMemory()
        {
            var caches = CachesOfTheirOwn();

            return new UnitAnswers(
                ForAnyUnitRememberedIn(caches),
                ItemsOfLeafUnits(caches),
                ItemsOfUpperUnits(caches),
                ThroughputRememberedIn(caches),
                SizesRememberedIn(caches));
        }

        public TeamMetricsService ForLeafUnits()
        {
            var caches = CachesOfTheirOwn();

            return new TeamMetricsService(
                ForAnyUnitRememberedIn(caches),
                ItemsOfLeafUnits(caches),
                ThroughputRememberedIn(caches),
                SizesRememberedIn(caches),
                SleRiskRememberedIn(caches),
                WorkOnFeaturesRememberedIn(caches),
                CreatedItemsRememberedIn(caches));
        }

        public UpperUnitMetricsService ForUpperUnits()
        {
            var caches = CachesOfTheirOwn();

            return new UpperUnitMetricsService(
                ForAnyUnitRememberedIn(caches),
                ItemsOfUpperUnits(caches),
                ThroughputRememberedIn(caches),
                SizesRememberedIn(caches));
        }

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

        private UnitMetrics ForAnyUnitRememberedIn(UnitMetricsCaches caches) => new(
            Mock.Of<ILogger<UnitMetrics>>(),
            ItemsOfAnyUnit(caches),
            caches,
            ThroughputRememberedIn(caches),
            Forecaster,
            Clock);

        private UnitSizeMetrics SizesRememberedIn(UnitMetricsCaches caches) => new(
            Mock.Of<ILogger<UnitSizeMetrics>>(),
            ItemsOfUpperUnits(caches),
            ItemSizesWithoutLevels.Read(),
            Features,
            caches,
            Clock);

        private SleRisk SleRiskRememberedIn(UnitMetricsCaches caches) => new(
            Mock.Of<ILogger<SleRisk>>(),
            ItemsOfLeafUnits(caches),
            new ForecastWindowFromTheTeam(),
            caches,
            Clock);

        private WorkOnFeatures WorkOnFeaturesRememberedIn(UnitMetricsCaches caches) => new(
            Mock.Of<ILogger<WorkOnFeatures>>(),
            ItemsOfLeafUnits(caches),
            Features,
            caches,
            Clock);

        private LeafUnitCreatedItems CreatedItemsRememberedIn(UnitMetricsCaches caches) => new(
            Mock.Of<ILogger<LeafUnitCreatedItems>>(),
            ItemsOfLeafUnits(caches),
            caches,
            Clock);

        private UnitThroughput ThroughputRememberedIn(UnitMetricsCaches caches)
            => new(ItemsOfAnyUnit(caches), caches, BlackoutPeriods, ThroughputFilter, Clock, Mock.Of<ILogger<UnitThroughput>>());

        private UnitItems ItemsOfAnyUnit(UnitMetricsCaches caches) => new(ItemsOfLeafUnits(caches), ItemsOfUpperUnits(caches));

        private LeafUnitItems ItemsOfLeafUnits(UnitMetricsCaches caches)
            => new(WorkItems, WorkItemTransitions, Clock, caches, Mock.Of<ILogger<LeafUnitItems>>());

        private UpperUnitItems ItemsOfUpperUnits(UnitMetricsCaches caches)
            => new(Features, FeatureTransitions, Clock, caches, Mock.Of<ILogger<UpperUnitItems>>());

        public static UnitMetricsCaches CachesOfTheirOwn()
        {
            var settings = new Mock<IAppSettingService>();
            settings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 1 });
            settings.Setup(service => service.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 30 });

            return new UnitMetricsCaches(new Cache<string, object>(), settings.Object);
        }
    }

    public sealed record UnitAnswers(
        UnitMetrics Metrics,
        LeafUnitItems LeafUnitItems,
        UpperUnitItems UpperUnitItems,
        UnitThroughput Throughput,
        UnitSizeMetrics Sizes);
}
