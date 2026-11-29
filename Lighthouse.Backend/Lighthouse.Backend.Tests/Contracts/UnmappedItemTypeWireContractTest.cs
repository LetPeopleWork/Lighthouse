using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Seeding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What a caller sees on the wire when a Team reads item types its connection lists for the Team level: the
    /// settings answer its types in the connection's spelling and whether it needs item types, a save naming a type
    /// the connection does not list is answered 400 with a code naming why, and asking to refresh a Team that needs
    /// item types is answered 409.
    /// </summary>
    public class UnmappedItemTypeWireContractTest : WireContractTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private static readonly string[] JustBug = ["Bug"];

        private static readonly string[] PaymentsTypes = ["User Story", "Bug"];

        private int payments;

        private int search;

        private int growth;

        [SetUp]
        public async Task AnUpgradedJiraConnectionHoldsThreeTeams()
        {
            using (var scope = NewScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                    .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
                connection.Name = Jira;
                dbContext.WorkTrackingSystemConnections.Add(connection);
                await dbContext.SaveChangesAsync();

                var teams = new[] { ATeam("Payments", connection.Id, ["User Story", "Bug"]), ATeam("Search", connection.Id, ["bug"]), ATeam("Growth", connection.Id, []) };
                dbContext.Teams.AddRange(teams);
                await dbContext.SaveChangesAsync();
                (payments, search, growth) = (teams[0].Id, teams[1].Id, teams[2].Id);
            }

            using (var scope = NewScope())
            {
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }
        }

        [Test]
        public async Task A_Teams_settings_carry_its_types_in_the_connections_spelling_and_whether_it_needs_item_types()
        {
            var searchSettings = await SettingsOf(search);
            var growthSettings = await SettingsOf(growth);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TypesIn(searchSettings), Is.EqualTo(JustBug),
                    $"WHAT: Search's settings read workItemTypes {searchSettings["workItemTypes"]?.ToJsonString()}. WHY: a unit reads its types in the spelling of its connection's list. HOW: answer the unit's effective types as workItemTypes.");
                Assert.That(searchSettings["needsItemTypes"]?.GetValue<bool>(), Is.False,
                    $"WHAT: Search's settings read needsItemTypes {searchSettings["needsItemTypes"]?.ToJsonString() ?? "absent"}. WHY: a Team that reads types does not need any. HOW: answer needsItemTypes false.");
                Assert.That(growthSettings["needsItemTypes"]?.GetValue<bool>(), Is.True,
                    $"WHAT: Growth's settings read needsItemTypes {growthSettings["needsItemTypes"]?.ToJsonString() ?? "absent"}. WHY: a Jira Team with no types is marked as needing item types. HOW: answer needsItemTypes true.");
            }
        }

        [Test]
        public async Task Saving_a_Team_with_a_type_its_connection_does_not_list_is_answered_400_naming_the_type_the_level_and_the_connection()
        {
            var settings = await SettingsOf(payments);
            settings["workItemTypes"] = new JsonArray("User Story", "Spike");

            using var response = await Client.PutAsync($"/api/latest/teams/{payments}", new StringContent(settings.ToJsonString(), Encoding.UTF8, "application/json"));
            var problem = await ProblemIn(response);
            var after = await SettingsOf(payments);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), $"WHAT: the save answered {(int)response.StatusCode}. WHY: a Team may only read types its connection lists for the Team level. HOW: answer 400.");
                Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo("team-item-type-not-on-level"), $"WHAT: the refusal carries code {problem?["code"]?.ToJsonString() ?? "none"}. WHY: the form tells this refusal from others by its code. HOW: set code team-item-type-not-on-level.");
                Assert.That(problem?["detail"]?.GetValue<string>() ?? string.Empty, Does.Contain("Spike").And.Contain("Team").And.Contain(Jira), $"WHAT: the refusal reads {problem?["detail"]?.ToJsonString() ?? "nothing"}. WHY: the person saving must learn which type is not on which level of which connection. HOW: name the type, the level and the connection.");
                Assert.That(TypesIn(after), Is.EqualTo(PaymentsTypes), $"WHAT: after the refused save Payments reads [{string.Join(", ", TypesIn(after))}]. WHY: a refused save saves nothing. HOW: refuse before saving.");
            }
        }

        [Test]
        public async Task Asking_to_refresh_a_Team_that_needs_item_types_is_answered_409()
        {
            using var response = await Client.PostAsync($"/api/latest/teams/{growth}", null);
            var problem = await ProblemIn(response);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict), $"WHAT: the refresh answered {(int)response.StatusCode}. WHY: a Team that needs item types is not refreshed until one is ticked. HOW: answer 409.");
                Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo("unit-needs-item-types"), $"WHAT: the refusal carries code {problem?["code"]?.ToJsonString() ?? "none"}. WHY: the page tells this refusal from others by its code. HOW: set code unit-needs-item-types.");
            }
        }

        private static string[] TypesIn(JsonObject settings)
            => settings["workItemTypes"] is JsonArray types ? [.. types.Select(type => type!.GetValue<string>())] : [];

        private static async Task<JsonNode?> ProblemIn(HttpResponseMessage response)
        {
            var body = await response.Content.ReadAsStringAsync();
            return string.IsNullOrWhiteSpace(body) ? null : JsonNode.Parse(body);
        }

        private async Task<JsonObject> SettingsOf(int teamId)
            => (await Client.GetFromJsonAsync<JsonObject>($"/api/latest/teams/{teamId}/settings"))!;

        private static Team ATeam(string name, int connectionId, List<string> types) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = $"project = {name.ToUpperInvariant()}",
            WorkItemTypes = types,
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            ThroughputHistory = 30,
        };
    }
}
