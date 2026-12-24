using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Microsoft.AspNetCore.Mvc;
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
        private static readonly CumulativeStateTimeDto Bars = new([]);
        private static readonly CumulativeStateTimeItemsDto Items = new("Review", []);
        private static readonly CumulativeStateTimeCandidatesDto Candidates = new([]);
        private static readonly FlowEfficiencyInfoDto Efficiency = new(true, true, 50, 10, 5);
        private static readonly AgeInStatePercentilesDto[] Ages = [];
        private static readonly PercentileValue[] Percentiles = [];
        private static readonly CycleTimePercentilesInfoDto Widget = new([], null!);

        [Test]
        public void The_leaf_unit_routes_hand_on_the_question_and_answer_with_what_comes_back()
        {
            var unit = new Team { Id = 1 };
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.FindTeam(1)).Returns(unit);
            var metrics = new Mock<ITeamMetricsService>();
            metrics.Setup(service => service.GetCumulativeStateTimeForTeam(unit, Earlier, Later, Selected, 7)).Returns(Bars);
            metrics.Setup(service => service.GetCumulativeStateTimeItemsForTeam(unit, "Review", Earlier, Later, Selected)).Returns(Items);
            metrics.Setup(service => service.GetCumulativeStateTimeCandidatesForTeam(unit, Earlier, Later)).Returns(Candidates);
            metrics.Setup(service => service.GetFlowEfficiencyInfoForTeam(unit, Earlier, Later)).Returns(Efficiency);
            metrics.Setup(service => service.GetAgeInStatePercentilesForTeam(unit, Earlier, Later)).Returns(Ages);
            metrics.Setup(service => service.GetNamedCycleTimePercentilesForTeam(unit, Earlier, Later, 7)).Returns(Percentiles);
            metrics.Setup(service => service.GetCycleTimePercentilesInfoForTeam(unit, Earlier, Later, 7)).Returns(Widget);
            var controller = new TeamMetricsController(units.Object, metrics.Object, null!, null!, null!, null!, null!, null!, null!, NullLogger<TeamMetricsController>.Instance, null!, null!, null!);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Answered(controller.GetCumulativeStateTime(1, Earlier, Later, Selected, 7)), Is.SameAs(Bars));
                Assert.That(Answered(controller.GetCumulativeStateTimeItems(1, "Review", Earlier, Later, Selected)), Is.SameAs(Items));
                Assert.That(Answered(controller.GetCumulativeStateTimeCandidates(1, Earlier, Later)), Is.SameAs(Candidates));
                Assert.That(Answered(controller.GetFlowEfficiencyInfo(1, Earlier, Later)), Is.SameAs(Efficiency));
                Assert.That(Answered(controller.GetAgeInStatePercentilesForTeam(1, Earlier, Later)), Is.SameAs(Ages));
                Assert.That(Answered(controller.GetCycleTimePercentilesForTeam(1, Earlier, Later, 7)), Is.SameAs(Percentiles));
                Assert.That(Answered(controller.GetCycleTimePercentilesInfo(1, Earlier, Later, 7)), Is.SameAs(Widget));

                Assert.That(controller.GetCumulativeStateTime(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCumulativeStateTimeItems(2, "Review", Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCumulativeStateTimeCandidates(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetFlowEfficiencyInfo(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetAgeInStatePercentilesForTeam(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCycleTimePercentilesForTeam(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCycleTimePercentilesInfo(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
            }
        }

        [Test]
        public void The_upper_unit_routes_hand_on_the_question_and_answer_with_what_comes_back()
        {
            var unit = new Portfolio { Id = 1 };
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.FindUpperUnit(1)).Returns(unit);
            var metrics = new Mock<IUpperUnitMetricsService>();
            metrics.Setup(service => service.GetCumulativeStateTimeForPortfolio(unit, Earlier, Later, Selected, 7)).Returns(Bars);
            metrics.Setup(service => service.GetCumulativeStateTimeItemsForPortfolio(unit, "Review", Earlier, Later, Selected)).Returns(Items);
            metrics.Setup(service => service.GetCumulativeStateTimeCandidatesForPortfolio(unit, Earlier, Later)).Returns(Candidates);
            metrics.Setup(service => service.GetFlowEfficiencyInfoForPortfolio(unit, Earlier, Later)).Returns(Efficiency);
            metrics.Setup(service => service.GetAgeInStatePercentilesForPortfolio(unit, Earlier, Later)).Returns(Ages);
            metrics.Setup(service => service.GetNamedCycleTimePercentilesForPortfolio(unit, Earlier, Later, 7)).Returns(Percentiles);
            metrics.Setup(service => service.GetCycleTimePercentilesInfoForPortfolio(unit, Earlier, Later, 7)).Returns(Widget);
            var controller = new PortfolioMetricsController(units.Object, metrics.Object, null!, null!, null!, null!, null!, null!, NullLogger<PortfolioMetricsController>.Instance, null!, null!, null!, null!);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Answered(controller.GetCumulativeStateTime(1, Earlier, Later, Selected, 7)), Is.SameAs(Bars));
                Assert.That(Answered(controller.GetCumulativeStateTimeItems(1, "Review", Earlier, Later, Selected)), Is.SameAs(Items));
                Assert.That(Answered(controller.GetCumulativeStateTimeCandidates(1, Earlier, Later)), Is.SameAs(Candidates));
                Assert.That(Answered(controller.GetFlowEfficiencyInfo(1, Earlier, Later)), Is.SameAs(Efficiency));
                Assert.That(Answered(controller.GetAgeInStatePercentiles(1, Earlier, Later)), Is.SameAs(Ages));
                Assert.That(Answered(controller.GetCycleTimePercentiles(1, Earlier, Later, 7)), Is.SameAs(Percentiles));
                Assert.That(Answered(controller.GetCycleTimePercentilesInfo(1, Earlier, Later, 7)), Is.SameAs(Widget));

                Assert.That(controller.GetCumulativeStateTime(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCumulativeStateTimeItems(2, "Review", Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCumulativeStateTimeCandidates(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetFlowEfficiencyInfo(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetAgeInStatePercentiles(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCycleTimePercentiles(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCycleTimePercentilesInfo(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
            }
        }

        private static object? Answered<T>(ActionResult<T> answer) => (answer.Result as OkObjectResult)?.Value;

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
