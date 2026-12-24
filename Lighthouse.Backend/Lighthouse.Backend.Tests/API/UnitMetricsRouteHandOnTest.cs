using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Reflection;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// What the time-in-state and named Cycle Time routes hand to the metrics service, on both levels.
    /// </summary>
    [TestFixture]
    public class UnitMetricsRouteHandOnTest
    {
        private static readonly DateTime Earlier = new(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Later = new(2026, 5, 2, 0, 0, 0, DateTimeKind.Utc);
        private static readonly int[] Selected = [3, 4];

        [Test]
        public void The_leaf_unit_routes_hand_on_what_they_were_asked()
        {
            var unit = new Team { Id = 1 };
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.FindTeam(1)).Returns(unit);
            var metrics = new Mock<ITeamMetricsService>();
            var controller = new TeamMetricsController(units.Object, metrics.Object, null!, null!, null!, null!, null!, null!, null!, NullLogger<TeamMetricsController>.Instance, null!, null!, null!);

            controller.GetCumulativeStateTime(1, Earlier, Later, Selected, 7);
            controller.GetCumulativeStateTimeItems(1, "Review", Earlier, Later, Selected);
            controller.GetCumulativeStateTimeCandidates(1, Earlier, Later);
            controller.GetFlowEfficiencyInfo(1, Earlier, Later);
            controller.GetAgeInStatePercentilesForTeam(1, Earlier, Later);
            controller.GetCycleTimePercentilesForTeam(1, Earlier, Later, 7);
            controller.GetCycleTimePercentilesInfo(1, Earlier, Later, 7);

            metrics.Verify(service => service.GetCumulativeStateTimeForTeam(unit, Earlier, Later, Selected, 7));
            metrics.Verify(service => service.GetCumulativeStateTimeItemsForTeam(unit, "Review", Earlier, Later, Selected));
            metrics.Verify(service => service.GetCumulativeStateTimeCandidatesForTeam(unit, Earlier, Later));
            metrics.Verify(service => service.GetFlowEfficiencyInfoForTeam(unit, Earlier, Later));
            metrics.Verify(service => service.GetAgeInStatePercentilesForTeam(unit, Earlier, Later));
            metrics.Verify(service => service.GetNamedCycleTimePercentilesForTeam(unit, Earlier, Later, 7));
            metrics.Verify(service => service.GetCycleTimePercentilesInfoForTeam(unit, Earlier, Later, 7));
        }

        [Test]
        public void The_upper_unit_routes_hand_on_what_they_were_asked()
        {
            var unit = new Portfolio { Id = 1 };
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.FindUpperUnit(1)).Returns(unit);
            var metrics = new Mock<IUpperUnitMetricsService>();
            var controller = new PortfolioMetricsController(units.Object, metrics.Object, null!, null!, null!, null!, null!, null!, NullLogger<PortfolioMetricsController>.Instance, null!, null!, null!, null!);

            controller.GetCumulativeStateTime(1, Earlier, Later, Selected, 7);
            controller.GetCumulativeStateTimeItems(1, "Review", Earlier, Later, Selected);
            controller.GetCumulativeStateTimeCandidates(1, Earlier, Later);
            controller.GetFlowEfficiencyInfo(1, Earlier, Later);
            controller.GetAgeInStatePercentiles(1, Earlier, Later);
            controller.GetCycleTimePercentiles(1, Earlier, Later, 7);
            controller.GetCycleTimePercentilesInfo(1, Earlier, Later, 7);

            metrics.Verify(service => service.GetCumulativeStateTimeForPortfolio(unit, Earlier, Later, Selected, 7));
            metrics.Verify(service => service.GetCumulativeStateTimeItemsForPortfolio(unit, "Review", Earlier, Later, Selected));
            metrics.Verify(service => service.GetCumulativeStateTimeCandidatesForPortfolio(unit, Earlier, Later));
            metrics.Verify(service => service.GetFlowEfficiencyInfoForPortfolio(unit, Earlier, Later));
            metrics.Verify(service => service.GetAgeInStatePercentilesForPortfolio(unit, Earlier, Later));
            metrics.Verify(service => service.GetNamedCycleTimePercentilesForPortfolio(unit, Earlier, Later, 7));
            metrics.Verify(service => service.GetCycleTimePercentilesInfoForPortfolio(unit, Earlier, Later, 7));
        }

        [TestCase(typeof(TeamMetricsController))]
        [TestCase(typeof(PortfolioMetricsController))]
        public void Reading_a_named_Cycle_Time_needs_no_premium_licence(Type controller)
        {
            var guarded = controller.GetMethods().Cast<MemberInfo>().Prepend(controller)
                .Where(member => member.Name.Contains("CycleTime") || member == controller)
                .Where(member => member.GetCustomAttributes<LicenseGuardAttribute>().Any());

            Assert.That(guarded, Is.Empty);
        }
    }
}
