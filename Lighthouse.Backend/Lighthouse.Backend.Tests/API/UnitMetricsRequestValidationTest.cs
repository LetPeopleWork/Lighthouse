using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// What the metric routes refuse before any metric is worked out, on both levels.
    /// </summary>
    [TestFixture]
    public class UnitMetricsRequestValidationTest
    {
        private static readonly DateTime Earlier = new(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Later = new(2026, 5, 2, 0, 0, 0, DateTimeKind.Utc);

        private readonly TeamMetricsController leaf = new(Mock.Of<IUnitReader>(), null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, NullLogger<TeamMetricsController>.Instance, null!, null!, null!, null!, null!, null!);
        private readonly PortfolioMetricsController upper = new(Mock.Of<IUnitReader>(), null!, null!, null!, null!, null!, null!, null!, null!, NullLogger<PortfolioMetricsController>.Instance, null!, null!, null!, null!, null!, null!, null!);

        [Test]
        public async Task Dates_in_the_wrong_order_are_a_bad_request()
        {
            var answers = new Dictionary<string, ActionResult?>
            {
                ["leaf unit, cumulative state time"] = leaf.GetCumulativeStateTime(1, Later, Earlier).Result,
                ["leaf unit, cumulative state time items"] = leaf.GetCumulativeStateTimeItems(1, "Build", Later, Earlier).Result,
                ["leaf unit, cumulative state time candidates"] = leaf.GetCumulativeStateTimeCandidates(1, Later, Earlier).Result,
                ["leaf unit, flow efficiency"] = leaf.GetFlowEfficiencyInfo(1, Later, Earlier).Result,
                ["leaf unit, age in state"] = leaf.GetAgeInStatePercentilesForTeam(1, Later, Earlier).Result,
                ["leaf unit, Work Item Age"] = leaf.GetWorkItemAgePercentilesForTeam(1, Later, Earlier).Result,
                ["leaf unit, share within the SLE"] = leaf.GetWithinSleInfo(1, Later, Earlier).Result,
                ["leaf unit, outliers"] = leaf.GetCycleTimeOutliers(1, Later, Earlier).Result,
                ["upper unit, Cycle Time percentiles"] = upper.GetCycleTimePercentiles(1, Later, Earlier).Result,
                ["upper unit, closed items"] = (await upper.GetCycleTimeData(1, Later, Earlier)).Result,
                ["upper unit, cumulative state time"] = upper.GetCumulativeStateTime(1, Later, Earlier).Result,
                ["upper unit, cumulative state time items"] = upper.GetCumulativeStateTimeItems(1, "Build", Later, Earlier).Result,
                ["upper unit, cumulative state time candidates"] = upper.GetCumulativeStateTimeCandidates(1, Later, Earlier).Result,
                ["upper unit, flow efficiency"] = upper.GetFlowEfficiencyInfo(1, Later, Earlier).Result,
                ["upper unit, age in state"] = upper.GetAgeInStatePercentiles(1, Later, Earlier).Result,
                ["upper unit, Work Item Age"] = upper.GetWorkItemAgePercentiles(1, Later, Earlier).Result,
                ["upper unit, share within the SLE"] = upper.GetWithinSleInfo(1, Later, Earlier).Result,
                ["upper unit, outliers"] = upper.GetCycleTimeOutliers(1, Later, Earlier).Result,
                ["upper unit, size percentiles"] = upper.GetSizePercentiles(1, Later, Earlier).Result,
            };

            Assert.That(answers.Where(answer => answer.Value is not BadRequestObjectResult).Select(answer => answer.Key), Is.Empty);
        }

        [Test]
        public void The_drill_down_without_a_state_is_a_bad_request()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(leaf.GetCumulativeStateTimeItems(1, null, Earlier, Later).Result, Is.InstanceOf<BadRequestObjectResult>());
                Assert.That(upper.GetCumulativeStateTimeItems(1, null, Earlier, Later).Result, Is.InstanceOf<BadRequestObjectResult>());
            }
        }

        [Test]
        public async Task A_single_day_is_accepted_and_only_the_unit_is_missing()
        {
            var answers = new Dictionary<string, ActionResult?>
            {
                ["leaf unit, cumulative state time"] = leaf.GetCumulativeStateTime(1, Earlier, Earlier).Result,
                ["leaf unit, cumulative state time items"] = leaf.GetCumulativeStateTimeItems(1, "Build", Earlier, Earlier).Result,
                ["leaf unit, cumulative state time candidates"] = leaf.GetCumulativeStateTimeCandidates(1, Earlier, Earlier).Result,
                ["leaf unit, flow efficiency"] = leaf.GetFlowEfficiencyInfo(1, Earlier, Earlier).Result,
                ["leaf unit, WIP"] = leaf.GetWipOverviewInfo(1, Earlier, Earlier).Result,
                ["leaf unit, Features worked on"] = leaf.GetFeaturesWorkedOnInfo(1, Earlier, Earlier).Result,
                ["leaf unit, total age"] = leaf.GetTotalWorkItemAgeInfo(1, Earlier, Earlier).Result,
                ["leaf unit, predictability"] = leaf.GetPredictabilityScoreInfo(1, Earlier, Earlier).Result,
                ["leaf unit, blocked over time"] = leaf.GetBlockedCountHistory(1, Earlier, Earlier).Result,
                ["upper unit, Cycle Time percentiles"] = upper.GetCycleTimePercentiles(1, Earlier, Earlier).Result,
                ["upper unit, Cycle Time comparison"] = upper.GetCycleTimePercentilesInfo(1, Earlier, Earlier).Result,
                ["upper unit, closed items"] = (await upper.GetCycleTimeData(1, Earlier, Earlier)).Result,
                ["upper unit, cumulative state time"] = upper.GetCumulativeStateTime(1, Earlier, Earlier).Result,
                ["upper unit, cumulative state time items"] = upper.GetCumulativeStateTimeItems(1, "Build", Earlier, Earlier).Result,
                ["upper unit, cumulative state time candidates"] = upper.GetCumulativeStateTimeCandidates(1, Earlier, Earlier).Result,
                ["upper unit, flow efficiency"] = upper.GetFlowEfficiencyInfo(1, Earlier, Earlier).Result,
                ["upper unit, age in state"] = upper.GetAgeInStatePercentiles(1, Earlier, Earlier).Result,
                ["upper unit, share within the SLE"] = upper.GetWithinSleInfo(1, Earlier, Earlier).Result,
                ["upper unit, outliers"] = upper.GetCycleTimeOutliers(1, Earlier, Earlier).Result,
                ["upper unit, size chart"] = (await upper.GetAllFeaturesForSizeChart(1, Earlier, Earlier)).Result,
                ["upper unit, size percentiles"] = upper.GetSizePercentiles(1, Earlier, Earlier).Result,
                ["upper unit, size comparison"] = upper.GetFeatureSizePercentilesInfo(1, Earlier, Earlier).Result,
                ["upper unit, Throughput"] = upper.GetThroughputInfo(1, Earlier, Earlier).Result,
                ["upper unit, arrivals"] = upper.GetArrivalsInfo(1, Earlier, Earlier).Result,
                ["upper unit, WIP"] = upper.GetWipOverviewInfo(1, Earlier, Earlier).Result,
                ["upper unit, total age"] = upper.GetTotalWorkItemAgeInfo(1, Earlier, Earlier).Result,
                ["upper unit, predictability"] = upper.GetPredictabilityScoreInfo(1, Earlier, Earlier).Result,
                ["upper unit, blocked over time"] = upper.GetBlockedCountHistory(1, Earlier, Earlier).Result,
            };

            Assert.That(answers.Where(answer => answer.Value is not NotFoundResult).Select(answer => $"{answer.Key}: {answer.Value}"), Is.Empty);
        }
    }
}
