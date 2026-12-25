using System.Net;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What the limits-over-time chart reads on the wire: the route of each level, the JSON names of a recorded
    /// day, the metric family asked for by name with Throughput when none is named, and the refusal of a family
    /// that does not exist. Which days come back is asserted at the over-time history instead.
    /// </summary>
    public class ProcessBehaviorOverTimeWireContractTest : WireContractTest
    {
        private const string UnknownFamilyName = "NotAProcessBehaviourFamily";

        [Test]
        public async Task A_leaf_unit_answers_its_recorded_limits()
        {
            var id = await GivenAUnitWithRecordedLimits(OwnerType.Team);

            await ThenTheRouteAnswers($"/api/latest/teams/{id}/metrics/process-behavior-over-time");
        }

        [Test]
        public async Task An_upper_unit_answers_its_recorded_limits()
        {
            var id = await GivenAUnitWithRecordedLimits(OwnerType.Portfolio);

            await ThenTheRouteAnswers($"/api/latest/portfolios/{id}/metrics/process-behavior-over-time");
        }

        private async Task ThenTheRouteAnswers(string route)
        {
            var unnamedFamily = await Client.GetAsync(route);
            var namedFamily = await Client.GetAsync($"{route}?type=Wip");
            var undeclaredNumber = await Client.GetAsync($"{route}?type=99");
            var unknownName = await Client.GetAsync($"{route}?type={UnknownFamilyName}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unnamedFamily.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(await unnamedFamily.Content.ReadAsStringAsync(), Is.EqualTo(
                    """[{"recordedAt":"2026-09-01","unpl":14,"average":9,"lnpl":4},{"recordedAt":"2026-09-08","unpl":15,"average":8,"lnpl":1}]"""));
                Assert.That(namedFamily.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(await namedFamily.Content.ReadAsStringAsync(), Is.EqualTo(
                    """[{"recordedAt":"2026-09-01","unpl":31,"average":22,"lnpl":13}]"""));
                Assert.That(undeclaredNumber.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                    "An empty answer would read as nothing recorded yet.");
                Assert.That(Enum.TryParse<ProcessBehaviorMetricType>(UnknownFamilyName, out _), Is.False,
                    "The name used for an unknown family became a real one, so it no longer tests the refusal.");
                Assert.That(unknownName.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            }
        }

        private async Task<int> GivenAUnitWithRecordedLimits(OwnerType level)
        {
            using var scope = NewScope();
            var connection = new WorkTrackingSystemConnection { Name = "Ocean Explorer tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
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

            var snapshots = scope.ServiceProvider.GetRequiredService<IProcessBehaviorSnapshotRepository>();
            snapshots.Add(Recorded(id, level, ProcessBehaviorMetricType.Throughput, new DateOnly(2026, 9, 8), 15, 8, 1));
            snapshots.Add(Recorded(id, level, ProcessBehaviorMetricType.Throughput, new DateOnly(2026, 9, 1), 14, 9, 4));
            snapshots.Add(Recorded(id, level, ProcessBehaviorMetricType.Wip, new DateOnly(2026, 9, 1), 31, 22, 13));
            await snapshots.Save();

            return id;
        }

        private static ProcessBehaviorSnapshot Recorded(int id, OwnerType level, ProcessBehaviorMetricType family, DateOnly day, int unpl, int average, int lnpl)
            => new() { OwnerId = id, OwnerType = level, MetricType = family, RecordedAt = day, Unpl = unpl, Average = average, Lnpl = lnpl };
    }
}
