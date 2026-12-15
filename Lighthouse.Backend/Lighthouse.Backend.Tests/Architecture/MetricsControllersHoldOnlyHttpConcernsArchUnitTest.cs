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

        private const string ChartBlackoutPortFullName = "Lighthouse.Backend.Modules.FlowMetrics.Application.IChartBlackoutDays";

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
                "WHAT: a metrics controller declares its own chart blackout helper. WHY: blackout marking must live in one capability, not in a copy per controller. HOW: delete the helper and call IChartBlackoutDays.");
        }

        [Test]
        public void EveryMetricsControllerMarksChartBlackoutDaysThroughTheBlackoutCapability()
        {
            var without = MetricsControllers()
                .Where(controller => controller.GetTypeDependencies().All(dependency => dependency.FullName != ChartBlackoutPortFullName))
                .Select(controller => controller.Name).ToList();

            Assert.That(without, Is.Empty,
                "WHAT: a metrics controller does not depend on IChartBlackoutDays. WHY: chart blackout days go only through that capability. HOW: inject IChartBlackoutDays and call it.");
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
                "WHAT: the Team metrics controller asks the metrics service with a ThroughputFilterMode. WHY: the choice of the filter mode belongs to the throughput view capability. HOW: delete the view methods and call IThroughputViewQuery.");
        }

        [Test]
        public void TheTeamControllerReadsThroughputViewsThroughTheViewCapability()
        {
            var team = MetricsControllers().Single(c => c.FullName == "Lighthouse.Backend.API.TeamMetricsController");

            Assert.That(team.GetTypeDependencies().Any(dependency => dependency.FullName == ThroughputViewPortFullName), Is.True,
                "WHAT: the Team metrics controller does not depend on IThroughputViewQuery. WHY: throughput, its process behaviour chart and the predictability score follow the requested view through that capability. HOW: inject IThroughputViewQuery and call it.");
        }

        private static IEnumerable<Class> MetricsControllers()
        {
            return Architecture.Classes.Where(c => MetricsControllerFullNames.Contains(c.FullName));
        }
    }
}
