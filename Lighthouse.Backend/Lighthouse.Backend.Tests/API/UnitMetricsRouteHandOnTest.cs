using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Reflection;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// What the time-in-state, named Cycle Time, Work Item Age and percentiles over time routes hand on, on both levels.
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
        private static readonly PercentileValue[] AgesOnTheLastDay = [new(50, 4)];
        private static readonly CycleTimePercentilesInfoDto Widget = new([], null!);

        [Test]
        public void The_leaf_unit_routes_hand_on_the_question_and_answer_with_what_comes_back()
        {
            var unit = new Team { Id = 1 };
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.FindTeam(1)).Returns(unit);
            var unitMetrics = new Mock<IUnitMetrics>();
            unitMetrics.Setup(service => service.CumulativeStateTime(unit, Earlier, Later, Selected, 7)).Returns(Bars);
            unitMetrics.Setup(service => service.CumulativeStateTimeItems(unit, "Review", Earlier, Later, Selected)).Returns(Items);
            unitMetrics.Setup(service => service.CumulativeStateTimeCandidates(unit, Earlier, Later)).Returns(Candidates);
            unitMetrics.Setup(service => service.FlowEfficiency(unit, Earlier, Later)).Returns(Efficiency);
            unitMetrics.Setup(service => service.AgeInStatePercentiles(unit, Earlier, Later)).Returns(Ages);
            unitMetrics.Setup(service => service.WorkItemAgePercentiles(unit, Later)).Returns(AgesOnTheLastDay);
            unitMetrics.Setup(service => service.NamedCycleTimePercentiles(unit, Earlier, Later, 7)).Returns(Percentiles);
            unitMetrics.Setup(service => service.CycleTimePercentilesComparison(unit, Earlier, Later, 7)).Returns(Widget);
            var controller = new TeamMetricsController(units.Object, unitMetrics.Object, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, NullLogger<TeamMetricsController>.Instance, null!, null!, null!, null!, null!, null!);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Answered(controller.GetCumulativeStateTime(1, Earlier, Later, Selected, 7)), Is.SameAs(Bars));
                Assert.That(Answered(controller.GetCumulativeStateTimeItems(1, "Review", Earlier, Later, Selected)), Is.SameAs(Items));
                Assert.That(Answered(controller.GetCumulativeStateTimeCandidates(1, Earlier, Later)), Is.SameAs(Candidates));
                Assert.That(Answered(controller.GetFlowEfficiencyInfo(1, Earlier, Later)), Is.SameAs(Efficiency));
                Assert.That(Answered(controller.GetAgeInStatePercentilesForTeam(1, Earlier, Later)), Is.SameAs(Ages));
                Assert.That(Answered(controller.GetWorkItemAgePercentilesForTeam(1, Earlier, Later)), Is.SameAs(AgesOnTheLastDay));
                Assert.That(Answered(controller.GetWorkItemAgePercentilesForTeam(1, Later, Later)), Is.SameAs(AgesOnTheLastDay), "A single day is a valid range.");
                Assert.That(Answered(controller.GetCycleTimePercentilesForTeam(1, Earlier, Later, 7)), Is.SameAs(Percentiles));
                Assert.That(Answered(controller.GetCycleTimePercentilesInfo(1, Earlier, Later, 7)), Is.SameAs(Widget));

                Assert.That(controller.GetCumulativeStateTime(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCumulativeStateTimeItems(2, "Review", Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCumulativeStateTimeCandidates(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetFlowEfficiencyInfo(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetAgeInStatePercentilesForTeam(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetWorkItemAgePercentilesForTeam(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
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
            var unitMetrics = new Mock<IUnitMetrics>();
            unitMetrics.Setup(service => service.CumulativeStateTime(unit, Earlier, Later, Selected, 7)).Returns(Bars);
            unitMetrics.Setup(service => service.CumulativeStateTimeItems(unit, "Review", Earlier, Later, Selected)).Returns(Items);
            unitMetrics.Setup(service => service.CumulativeStateTimeCandidates(unit, Earlier, Later)).Returns(Candidates);
            unitMetrics.Setup(service => service.FlowEfficiency(unit, Earlier, Later)).Returns(Efficiency);
            unitMetrics.Setup(service => service.AgeInStatePercentiles(unit, Earlier, Later)).Returns(Ages);
            unitMetrics.Setup(service => service.WorkItemAgePercentiles(unit, Later)).Returns(AgesOnTheLastDay);
            unitMetrics.Setup(service => service.NamedCycleTimePercentiles(unit, Earlier, Later, 7)).Returns(Percentiles);
            unitMetrics.Setup(service => service.CycleTimePercentilesComparison(unit, Earlier, Later, 7)).Returns(Widget);
            var controller = new PortfolioMetricsController(units.Object, unitMetrics.Object, null!, null!, null!, null!, null!, null!, null!, null!, NullLogger<PortfolioMetricsController>.Instance, null!, null!, null!, null!, null!, null!, null!);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Answered(controller.GetCumulativeStateTime(1, Earlier, Later, Selected, 7)), Is.SameAs(Bars));
                Assert.That(Answered(controller.GetCumulativeStateTimeItems(1, "Review", Earlier, Later, Selected)), Is.SameAs(Items));
                Assert.That(Answered(controller.GetCumulativeStateTimeCandidates(1, Earlier, Later)), Is.SameAs(Candidates));
                Assert.That(Answered(controller.GetFlowEfficiencyInfo(1, Earlier, Later)), Is.SameAs(Efficiency));
                Assert.That(Answered(controller.GetAgeInStatePercentiles(1, Earlier, Later)), Is.SameAs(Ages));
                Assert.That(Answered(controller.GetWorkItemAgePercentiles(1, Earlier, Later)), Is.SameAs(AgesOnTheLastDay));
                Assert.That(Answered(controller.GetWorkItemAgePercentiles(1, Later, Later)), Is.SameAs(AgesOnTheLastDay), "A single day is a valid range.");
                Assert.That(Answered(controller.GetCycleTimePercentiles(1, Earlier, Later, 7)), Is.SameAs(Percentiles));
                Assert.That(Answered(controller.GetCycleTimePercentilesInfo(1, Earlier, Later, 7)), Is.SameAs(Widget));

                Assert.That(controller.GetCumulativeStateTime(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCumulativeStateTimeItems(2, "Review", Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCumulativeStateTimeCandidates(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetFlowEfficiencyInfo(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetAgeInStatePercentiles(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetWorkItemAgePercentiles(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCycleTimePercentiles(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetCycleTimePercentilesInfo(2, Earlier, Later).Result, Is.InstanceOf<NotFoundResult>());
            }
        }

        [Test]
        public void The_percentiles_over_time_routes_hand_on_the_family_the_horizon_and_the_dates()
        {
            var history = new Mock<IOverTimeHistory>();
            history.SetReturnsDefault<OverTimeAnswer<IReadOnlyList<PercentilesOverTimeSnapshot>>>(new NoSuchUnit<IReadOnlyList<PercentilesOverTimeSnapshot>>());
            history.Setup(recorded => recorded.Percentiles(UnitId.ForTeam(1), MetricType.WorkItemAge, 30, Earlier, Later)).Returns(RecordedOn(new DateOnly(2026, 5, 1)));
            history.Setup(recorded => recorded.Percentiles(UnitId.ForPortfolio(1), MetricType.WorkItemAge, 30, Earlier, Later)).Returns(RecordedOn(new DateOnly(2026, 5, 2)));
            var leaf = new TeamMetricsController(null!, null!, null!, null!, null!, null!, null!, null!, null!, history.Object, null!, null!, null!, null!, null!, null!, null!, null!, null!);
            var upper = new PortfolioMetricsController(null!, null!, null!, null!, null!, null!, null!, history.Object, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(DaysOf(leaf.GetPercentilesOverTime(1, 30, MetricType.WorkItemAge, Earlier, Later)), Is.EqualTo("2026-05-01 WorkItemAge"));
                Assert.That(DaysOf(upper.GetPercentilesOverTime(1, 30, MetricType.WorkItemAge, Earlier, Later)), Is.EqualTo("2026-05-02 WorkItemAge"));
            }
        }

        private static Series<IReadOnlyList<PercentilesOverTimeSnapshot>> RecordedOn(DateOnly day)
            => new([new PercentilesOverTimeSnapshot { RecordedAt = day, MetricType = MetricType.WorkItemAge }]);

        private static string DaysOf(ActionResult<IEnumerable<PercentilesOverTimeSnapshotDto>> answer)
            => Answered(answer) is IEnumerable<PercentilesOverTimeSnapshotDto> days ? string.Join(", ", days.Select(day => $"{day.RecordedAt} {day.MetricType}")) : "no days";

        private static object? Answered<T>(ActionResult<T> answer) => (answer.Result as OkObjectResult)?.Value;

        [TestCase(typeof(TeamMetricsController))]
        [TestCase(typeof(PortfolioMetricsController))]
        public void Reading_a_Cycle_Time_or_the_Work_Item_Age_needs_no_premium_licence(Type controller)
        {
            var guarded = controller.GetMethods().Cast<MemberInfo>().Prepend(controller)
                .Where(member => member.Name.Contains("CycleTime") || member.Name.Contains("WorkItemAge") || member == controller)
                .Where(member => member.GetCustomAttributes<LicenseGuardAttribute>().Any());

            Assert.That(guarded, Is.Empty);
        }
    }
}
