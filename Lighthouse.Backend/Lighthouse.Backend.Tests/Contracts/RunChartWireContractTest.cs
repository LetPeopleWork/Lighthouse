using System.Net;
using System.Text.Json;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What a run chart sends on the wire: the route of each level and the JSON names of the chart and of its items.
    /// A field that drops off leaves a chart or a dialog column blank with no error anywhere. The values are
    /// asserted on the controllers and on the rows themselves.
    /// </summary>
    public class RunChartWireContractTest : WireContractTest
    {
        private const string Range = "?startDate=2026-09-01&endDate=2026-09-10";

        private static readonly string[] ChartNames = ["blackoutDayIndices", "history", "total", "workItemsPerUnitOfTime"];

        private static readonly string[] LeafItemNames =
        [
            "additionalFieldValues", "approximate", "blockedSince", "closedDate", "closedDay", "currentStateEnteredAt",
            "currentStateEnteredDay", "cycleTime", "estimate", "id", "isBlocked", "name", "namedCycleTimes",
            "parentWorkItemReference", "referenceId", "startedDate", "startedDay", "state", "stateCategory", "tags", "type",
            "url", "workItemAge",
        ];

        private static readonly string[] UpperItemNames = [.. LeafItemNames, "owningTeam", "size"];

        private static readonly DateTime Started = new(2026, 9, 2, 12, 0, 0, DateTimeKind.Utc);

        [Test]
        public async Task A_unit_on_either_level_sends_its_run_charts_with_every_name_the_dialog_reads()
        {
            var (leafUnit, upperUnit) = await GivenAnItemClosedInTheRangeOnEachLevel();

            foreach (var chart in new[] { "throughput", "arrivals", "wipOverTime" })
            {
                await ThenTheChartCarries($"/api/latest/teams/{leafUnit}/metrics/{chart}", LeafItemNames);
            }

            foreach (var chart in new[] { "throughput", "started", "arrivals", "wipOverTime" })
            {
                var item = await ThenTheChartCarries($"/api/latest/portfolios/{upperUnit}/metrics/{chart}", UpperItemNames);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(item.GetProperty("size").GetInt32(), Is.EqualTo(4), chart);
                    Assert.That(item.GetProperty("owningTeam").GetString(), Is.EqualTo("Platform Group"), chart);
                }
            }
        }

        private async Task<JsonElement> ThenTheChartCarries(string route, string[] itemNames)
        {
            var response = await Client.GetAsync(route + Range);
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), body);

            var chart = JsonElement.Parse(body);
            var item = chart.GetProperty("workItemsPerUnitOfTime").EnumerateObject()
                .SelectMany(day => day.Value.EnumerateArray())
                .First();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(chart.EnumerateObject().Select(property => property.Name), Is.EquivalentTo(ChartNames), route);
                Assert.That(item.EnumerateObject().Select(property => property.Name), Is.EquivalentTo(itemNames), route);
            }

            return item;
        }

        private async Task<(int LeafUnit, int UpperUnit)> GivenAnItemClosedInTheRangeOnEachLevel()
        {
            using var scope = NewScope();
            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };

            var leafUnits = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
            var leafUnit = new Team { Name = "Ocean Explorer", StoredOn = connection, DoneItemsCutoffDays = 0 };
            leafUnits.Add(leafUnit);
            await leafUnits.Save();

            var upperUnits = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            var upperUnit = new Portfolio { Name = "Ocean Explorer roadmap", StoredOn = connection };
            upperUnits.Add(upperUnit);
            await upperUnits.Save();

            var items = scope.ServiceProvider.GetRequiredService<IWorkItemRepository>();
            items.Add(new WorkItem
            {
                Team = leafUnit,
                TeamId = leafUnit.Id,
                ReferenceId = "I-1",
                Name = "Item",
                Type = "User Story",
                State = "Done",
                StateCategory = StateCategories.Done,
                CreatedDate = Started,
                StartedDate = Started,
                ClosedDate = Started.AddDays(4),
                Order = "I-1",
            });
            await items.Save();

            var features = scope.ServiceProvider.GetRequiredService<IRepository<Feature>>();
            var feature = new Feature
            {
                ReferenceId = "F-1",
                Name = "Feature",
                Type = "Epic",
                State = "Done",
                StateCategory = StateCategories.Done,
                CreatedDate = Started,
                StartedDate = Started,
                ClosedDate = Started.AddDays(4),
                Order = "F-1",
                OwningTeam = "Platform Group",
            };
            feature.UpperUnits.Add(upperUnit);
            feature.FeatureWork.Add(new FeatureWork(leafUnit, 0, 4, feature));
            features.Add(feature);
            await features.Save();

            return (leafUnit.Id, upperUnit.Id);
        }
    }
}
