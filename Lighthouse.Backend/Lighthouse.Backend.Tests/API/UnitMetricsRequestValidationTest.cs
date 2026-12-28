using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// What the time-in-state and Work Item Age routes refuse before any metric is worked out, on both levels.
    /// </summary>
    [TestFixture]
    public class UnitMetricsRequestValidationTest
    {
        private static readonly DateTime Earlier = new(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Later = new(2026, 5, 2, 0, 0, 0, DateTimeKind.Utc);

        private readonly TeamMetricsController leaf = new(Mock.Of<IUnitReader>(), null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, NullLogger<TeamMetricsController>.Instance, null!, null!, null!, null!, null!, null!);
        private readonly PortfolioMetricsController upper = new(Mock.Of<IUnitReader>(), null!, null!, null!, null!, null!, null!, null!, null!, null!, NullLogger<PortfolioMetricsController>.Instance, null!, null!, null!, null!, null!, null!, null!);

        [Test]
        public void Dates_in_the_wrong_order_are_a_bad_request()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(leaf.GetCumulativeStateTime(1, Later, Earlier).Result, Is.InstanceOf<BadRequestObjectResult>());
                Assert.That(leaf.GetFlowEfficiencyInfo(1, Later, Earlier).Result, Is.InstanceOf<BadRequestObjectResult>());
                Assert.That(upper.GetFlowEfficiencyInfo(1, Later, Earlier).Result, Is.InstanceOf<BadRequestObjectResult>());
                Assert.That(leaf.GetAgeInStatePercentilesForTeam(1, Later, Earlier).Result, Is.InstanceOf<BadRequestObjectResult>());
                Assert.That(leaf.GetWorkItemAgePercentilesForTeam(1, Later, Earlier).Result, Is.InstanceOf<BadRequestObjectResult>());
                Assert.That(upper.GetWorkItemAgePercentiles(1, Later, Earlier).Result, Is.InstanceOf<BadRequestObjectResult>());
            }
        }

        [Test]
        public void The_drill_down_without_a_state_is_a_bad_request()
        {
            Assert.That(leaf.GetCumulativeStateTimeItems(1, null, Earlier, Later).Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void A_single_day_is_accepted()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(leaf.GetFlowEfficiencyInfo(1, Earlier, Earlier).Result, Is.Not.InstanceOf<BadRequestObjectResult>());
                Assert.That(upper.GetFlowEfficiencyInfo(1, Earlier, Earlier).Result, Is.Not.InstanceOf<BadRequestObjectResult>());
            }
        }
    }
}
