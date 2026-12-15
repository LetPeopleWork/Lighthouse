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

        private static IEnumerable<Class> MetricsControllers()
        {
            return Architecture.Classes.Where(c => MetricsControllerFullNames.Contains(c.FullName));
        }
    }
}
