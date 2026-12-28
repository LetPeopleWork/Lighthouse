using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Extensions;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class MetricsControllersHoldOnlyHttpConcernsArchUnitTest
    {
        private static readonly string[] MetricsControllerFullNames =
        [
            "Lighthouse.Backend.API.TeamMetricsController",
            "Lighthouse.Backend.API.PortfolioMetricsController",
        ];

        private static readonly string[] ChartBlackoutMethodNames = ["GetBlackoutDayIndicesArray", "AnnotateBlackoutDays"];

        private const string StillToMove = "TeamFeatureSizeMetricsController";

        private const string ThroughputViewPortFullName = "Lighthouse.Backend.Modules.FlowMetrics.Application.IThroughputViewQuery";

        private static readonly string[] OverTimeSeriesPortFullNames =
        [
            "Lighthouse.Backend.Modules.FlowMetrics.Application.IPercentilesOverTimeSeriesQuery",
            "Lighthouse.Backend.Modules.FlowMetrics.Application.IProcessBehaviorSeriesQuery",
            "Lighthouse.Backend.Modules.FlowMetrics.Application.IWithinSleOverTimeSeriesQuery",
        ];

        private const string OverTimeHistoryFullName = "Lighthouse.Backend.Modules.FlowMetrics.Application.OverTimeHistory";

        private const string OverTimeHistoryPortFullName = "Lighthouse.Backend.Modules.FlowMetrics.Application.IOverTimeHistory";

        private const string ChartBlackoutPortFullName = "Lighthouse.Backend.Modules.FlowMetrics.Application.IChartBlackoutDays";

        private const string ProcessBehaviourReaderFullName = "Lighthouse.Backend.Modules.FlowMetrics.Application.ProcessBehaviourReader";

        private static readonly string[] ForecastAndBlackoutReadFullNames =
        [
            "Lighthouse.Backend.Modules.Forecasting.Contracts.IItemForecastReader",
            "Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IBlackoutPeriodService",
        ];

        private const string FeatureForecastContextPortFullName = "Lighthouse.Backend.Modules.Forecasting.Contracts.IFeatureForecastContext";

        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        [Test]
        public void TheCheckedControllersAreEveryMetricsControllerOfTheApiExceptTheOneStillToMove()
        {
            var population = Architecture.Classes
                .Where(c => c.Namespace.FullName == "Lighthouse.Backend.API" && c.Name.EndsWith("MetricsController", StringComparison.Ordinal) && c.Name != StillToMove)
                .Select(c => c.FullName);

            Assert.That(MetricsControllerFullNames, Is.EquivalentTo(population),
                "WHAT: the controllers this rule checks differ from the metrics controllers of the API namespace. WHY: a rule over a list that silently loses or lacks a controller checks nothing. HOW: add the new controller to the list, or name it as the one still to move.");
        }

        [Test]
        public void NeitherMetricsControllerMarksChartBlackoutDaysItself()
        {
            var declared = MetricsControllers().SelectMany(controller => controller.GetMethodMembers()
                .Where(method => method.IsDeclaredIn(controller) && ChartBlackoutMethodNames.Any(name => method.Name.StartsWith(name + "(", StringComparison.Ordinal)))
                .Select(method => $"{controller.Name}.{method.Name}")).ToList();

            Assert.That(declared, Is.Empty,
                "WHAT: a metrics controller declares its own chart blackout helper. WHY: blackout marking must live in one capability, not in a copy per controller. HOW: delete the helper and call ProcessBehaviourReader.");
        }

        [Test]
        public void EveryMetricsControllerTakesItsChartsMarkedThroughTheBlackoutCapability()
        {
            var without = MetricsControllers()
                .Where(controller => controller.GetTypeDependencies().All(dependency => dependency.FullName != ProcessBehaviourReaderFullName))
                .Select(controller => controller.Name).ToList();
            var marking = MetricsControllers()
                .Where(controller => controller.GetTypeDependencies().Any(dependency => dependency.FullName == ChartBlackoutPortFullName))
                .Select(controller => controller.Name).ToList();
            var reader = Architecture.Classes.Single(c => c.FullName == ProcessBehaviourReaderFullName);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(without, Is.Empty,
                    "WHAT: a metrics controller does not depend on ProcessBehaviourReader. WHY: its process behaviour charts, and their blackout days, come only from that reader. HOW: inject ProcessBehaviourReader and call it.");
                Assert.That(marking, Is.Empty,
                    "WHAT: a metrics controller depends on IChartBlackoutDays. WHY: it would mark blackout days itself, beside the reader that marks them for every way of asking. HOW: take the chart from ProcessBehaviourReader.");
                Assert.That(reader.GetTypeDependencies().Any(dependency => dependency.FullName == ChartBlackoutPortFullName), Is.True,
                    "WHAT: ProcessBehaviourReader does not depend on IChartBlackoutDays. WHY: chart blackout days go only through that capability. HOW: inject IChartBlackoutDays and call it.");
            }
        }

        [Test]
        public void TheTeamControllerChoosesNoThroughputFilterModeItself()
        {
            var team = MetricsControllers().Single(c => c.FullName == "Lighthouse.Backend.API.TeamMetricsController");

            var passingAMode = team.GetMethodMembers()
                .SelectMany(method => method.GetCalledMethods().Select(called => $"{method.Name} -> {called.Name}"))
                .Where(call => call.Contains("ThroughputFilterMode", StringComparison.Ordinal))
                .ToList();

            Assert.That(passingAMode, Is.Empty,
                "WHAT: the Team metrics controller asks for metrics with a ThroughputFilterMode. WHY: the choice of the filter mode belongs to the throughput view capability. HOW: delete the view methods and call IThroughputViewQuery.");
        }

        [Test]
        public void TheTeamControllerReadsThroughputViewsThroughTheViewCapability()
        {
            var team = MetricsControllers().Single(c => c.FullName == "Lighthouse.Backend.API.TeamMetricsController");

            Assert.That(team.GetTypeDependencies().Any(dependency => dependency.FullName == ThroughputViewPortFullName), Is.True,
                "WHAT: the Team metrics controller does not depend on IThroughputViewQuery. WHY: throughput, its process behaviour chart and the predictability score follow the requested view through that capability. HOW: inject IThroughputViewQuery and call it.");
        }

        [Test]
        public void NeitherMetricsControllerReadsAnOverTimeSeriesPortItself()
        {
            var reading = MetricsControllers()
                .SelectMany(controller => controller.GetTypeDependencies().Where(dependency => OverTimeSeriesPortFullNames.Contains(dependency.FullName)).Select(dependency => $"{controller.Name} -> {dependency.Name}"))
                .ToList();

            Assert.That(reading, Is.Empty,
                "WHAT: a metrics controller depends on an over-time series port. WHY: the window, horizon and type checks live in one capability that reads the series. HOW: call IOverTimeHistory instead.");
        }

        [Test]
        public void OnlyTheOverTimeHistoryReadsTheOverTimeSeriesPorts()
        {
            var readers = Architecture.Classes
                .Where(c => c.GetTypeDependencies().Any(dependency => OverTimeSeriesPortFullNames.Contains(dependency.FullName))
                    && !c.ImplementedInterfaces.Any(implemented => OverTimeSeriesPortFullNames.Contains(implemented.FullName))
                    && !c.FullName.StartsWith("Lighthouse.Backend.Modules.FlowMetrics.FlowMetricsModule", StringComparison.Ordinal))
                .Select(c => c.FullName);

            Assert.That(readers, Is.EquivalentTo(new[] { OverTimeHistoryFullName }),
                "WHAT: the classes that read the over-time series ports are not exactly OverTimeHistory. WHY: the window, horizon and type checks live in one capability that reads the series. HOW: let only OverTimeHistory take the three ports, and no other class.");
        }

        [Test]
        public void EveryMetricsControllerReadsOverTimeSeriesThroughTheOverTimeHistory()
        {
            var without = MetricsControllers()
                .Where(controller => controller.GetTypeDependencies().All(dependency => dependency.FullName != OverTimeHistoryPortFullName))
                .Select(controller => controller.Name).ToList();

            Assert.That(without, Is.Empty, "WHAT: a metrics controller does not depend on IOverTimeHistory. WHY: percentiles, process behavior and within-SLE over time are answered by it. HOW: inject IOverTimeHistory and call it.");
        }

        [Test]
        public void NeitherMetricsControllerReadsStoredForecastsOrBlackoutDaysItself()
        {
            var reading = MetricsControllers()
                .SelectMany(controller => controller.GetTypeDependencies().Where(dependency => ForecastAndBlackoutReadFullNames.Contains(dependency.FullName)).Select(dependency => $"{controller.Name} -> {dependency.Name}"))
                .ToList();

            Assert.That(reading, Is.Empty,
                "WHAT: a metrics controller depends on the stored forecast reader or the blackout period service. WHY: the forecasts, blackout days and unit names of a Feature list are gathered in one capability, not once per controller. HOW: call IFeatureForecastContext instead.");
        }

        [Test]
        public void EveryMetricsControllerGathersFeatureForecastsThroughTheFeatureForecastContext()
        {
            var without = MetricsControllers()
                .Where(controller => controller.GetTypeDependencies().All(dependency => dependency.FullName != FeatureForecastContextPortFullName))
                .Select(controller => controller.Name).ToList();

            Assert.That(without, Is.Empty,
                "WHAT: a metrics controller does not depend on IFeatureForecastContext. WHY: Feature lists get their forecasts, blackout days and unit names through that capability. HOW: inject IFeatureForecastContext and call OfFeatures.");
        }

        private static IEnumerable<Class> MetricsControllers()
        {
            return Architecture.Classes.Where(c => MetricsControllerFullNames.Contains(c.FullName));
        }
    }
}
