using System.Net;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What the percentiles-over-time chart reads on the wire: the route of each level, the horizon asked for and
    /// the JSON names of a recorded day. Which days come back is asserted at the over-time history instead.
    /// </summary>
    public class PercentilesOverTimeWireContractTest : WireContractTest
    {
        [Test]
        public async Task A_unit_on_either_level_answers_its_recorded_percentiles()
        {
            var leafUnitId = await GivenAUnitWithRecordedPercentiles(OwnerType.Team);
            var upperUnitId = await GivenAUnitWithRecordedPercentiles(OwnerType.Portfolio);

            await ThenTheRouteAnswers($"/api/latest/teams/{leafUnitId}/metrics/percentiles-over-time");
            await ThenTheRouteAnswers($"/api/latest/portfolios/{upperUnitId}/metrics/percentiles-over-time");
        }

        private async Task ThenTheRouteAnswers(string route)
        {
            var recorded = await Client.GetAsync($"{route}?horizon=30");
            var nothingRecorded = await Client.GetAsync($"{route}?horizon=90");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recorded.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(await recorded.Content.ReadAsStringAsync(), Is.EqualTo(
                    """[{"recordedAt":"2026-09-01","metricType":"CycleTime","p50":3,"p70":4,"p85":6,"p95":8},{"recordedAt":"2026-09-08","metricType":"CycleTime","p50":5,"p70":7,"p85":9,"p95":12}]"""));
                Assert.That(nothingRecorded.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(await nothingRecorded.Content.ReadAsStringAsync(), Is.EqualTo("[]"));
            }
        }

        private async Task<int> GivenAUnitWithRecordedPercentiles(OwnerType level)
        {
            using var scope = NewScope();
            var connection = new WorkTrackingSystemConnection { Name = $"Tracker of the {level}", WorkTrackingSystem = WorkTrackingSystems.Jira };
            int id;

            if (level == OwnerType.Team)
            {
                var units = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
                var unit = new Team { Name = "Ocean Explorer", StoredOn = connection };
                units.Add(unit);
                await units.Save();
                id = unit.Id;
            }
            else
            {
                var units = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
                var unit = new Portfolio { Name = "Ocean Explorer roadmap", StoredOn = connection };
                units.Add(unit);
                await units.Save();
                id = unit.Id;
            }

            var snapshots = scope.ServiceProvider.GetRequiredService<IPercentilesOverTimeSnapshotRepository>();
            snapshots.Add(Recorded(id, level, 30, new DateOnly(2026, 9, 8), 5, 7, 9, 12));
            snapshots.Add(Recorded(id, level, 30, new DateOnly(2026, 9, 1), 3, 4, 6, 8));
            snapshots.Add(Recorded(id, level, 60, new DateOnly(2026, 9, 1), 31, 32, 33, 34));
            await snapshots.Save();

            return id;
        }

        private static PercentilesOverTimeSnapshot Recorded(int id, OwnerType level, int horizon, DateOnly day, int p50, int p70, int p85, int p95)
            => new() { OwnerId = id, OwnerType = level, MetricType = MetricType.CycleTime, Horizon = horizon, RecordedAt = day, P50 = p50, P70 = p70, P85 = p85, P95 = p95 };
    }
}
