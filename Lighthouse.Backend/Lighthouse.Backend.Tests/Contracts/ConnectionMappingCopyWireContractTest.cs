using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What the Connection mapping tab and the separately released clients read and send to copy a mapping: a System Admin
    /// reads what copying one connection's mapping onto another would change and sends the copy back with the versions
    /// and the units the preview named; the refusals carry codes a caller tells apart; a signed-in user who is no admin
    /// can neither preview nor copy.
    ///
    /// The installation is an upgraded one with two Jira connections and an Azure DevOps one. The source lists Story,
    /// Bug, Task on its Team level and Epic on its Portfolio level (Source Team ticks Story, Bug, Task). The target lists
    /// Story, Spike on its Team level and Epic on its Portfolio level (Platform Team ticks Story and Spike, Ops Team
    /// ticks Spike only). Two Linear connections hold no unit. The installation holds no Premium licence, so every row
    /// is also a row that a System Admin previews and copies on any licence.
    /// </summary>
    public class ConnectionMappingCopyWireContractTest : WireContractTest
    {
        private static readonly string[] TheNamesOfAPreview =
            ["targetConnectionId", "sourceConnectionId", "targetVersion", "sourceVersion", "levels", "removed", "stopReading", "leftWithNone", "alreadyTheSame"];

        private static readonly string[] TheNamesOfARemovedType = ["level", "type"];

        private static readonly string[] TheNamesOfAStoppingUnit = ["level", "id", "name", "types"];

        private static readonly string[] TheNamesOfAUnitLeftWithNone = ["level", "id", "name"];

        private static readonly string[] StoryBugTask = ["Story", "Bug", "Task"];

        private static readonly string[] StorySpike = ["Story", "Spike"];

        private static readonly string[] StorySpikeTask = ["Story", "Spike", "Task"];

        private static readonly string[] TheLevelKeys = ["Team", "Portfolio"];

        private static readonly string[] TheNamesOfAType = ["name", "onBothLevels"];

        private static readonly string[] TeamSpike = ["Team Spike"];

        private int source;

        private int target;

        private int azureDevOps;

        private int linearOne;

        private int linearTwo;

        private int platformTeam;

        private int opsTeam;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged).WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                // No Premium licence at all: every row of this fixture shows a System Admin copies on any licence.
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ =>
                {
                    var licence = new Mock<ILicenseService>();
                    licence.Setup(service => service.CanUsePremiumFeatures()).Returns(false);
                    return licence.Object;
                });
            }));

        [SetUp]
        public async Task TwoUpgradedJiraConnectionsHoldTheirTeams()
        {
            using (var scope = NewScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var connections = new[]
                {
                    AConnection(WorkTrackingSystems.Jira, "source.atlassian.net"),
                    AConnection(WorkTrackingSystems.Jira, "target.atlassian.net"),
                    AConnection(WorkTrackingSystems.AzureDevOps, "dev.azure.com/letpeoplework"),
                    AConnection(WorkTrackingSystems.Linear, "linear.app/one"),
                    AConnection(WorkTrackingSystems.Linear, "linear.app/two"),
                };
                dbContext.WorkTrackingSystemConnections.AddRange(connections);
                await dbContext.SaveChangesAsync();
                (source, target, azureDevOps, linearOne, linearTwo) = (connections[0].Id, connections[1].Id, connections[2].Id, connections[3].Id, connections[4].Id);

                var teams = new[]
                {
                    ATeam("Source Team", source, ["Story", "Bug", "Task"]),
                    ATeam("Platform Team", target, ["Story", "Spike"]),
                    ATeam("Ops Team", target, ["Spike"]),
                };
                dbContext.Teams.AddRange(teams);
                await dbContext.SaveChangesAsync();
                (platformTeam, opsTeam) = (teams[1].Id, teams[2].Id);
            }

            using (var scope = NewScope())
            {
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }
        }

        [TestCase("/api/latest/connection-mappings/{0}/copy-preview?from={1}")]
        [TestCase("/api/v1/connection-mappings/{0}/copy-preview?from={1}")]
        public async Task A_System_Admin_reads_what_a_copy_would_change_per_level_and_per_unit(string route)
        {
            var path = string.Format(CultureInfo.InvariantCulture, route, target, source);

            using var response = await Client.AsSystemAdmin().GetAsync(path);
            var body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"WHAT: GET {path} answered {(int)response.StatusCode} {body}. WHY: the copy dialog shows what the copy would do before it is made. HOW: answer the preview to a System Admin.");
            var preview = JsonNode.Parse(body)!.AsObject();
            var levels = preview["levels"]!.AsArray();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(preview.Select(member => member.Key), Is.SupersetOf(TheNamesOfAPreview),
                    $"WHAT: the preview came as {body}. WHY: the dialog and the clients read these names. HOW: serialise the preview with targetConnectionId, sourceConnectionId, targetVersion, sourceVersion, levels, removed, stopReading, leftWithNone and alreadyTheSame.");
                Assert.That((preview["targetConnectionId"]!.GetValue<int>(), preview["sourceConnectionId"]!.GetValue<int>()), Is.EqualTo((target, source)),
                    $"WHAT: the preview came as {body}. WHY: a caller matches the preview to the two connections. HOW: answer both ids.");
                Assert.That(preview["targetVersion"]!.GetValue<string>(), Is.Not.Empty.And.Not.EqualTo(preview["sourceVersion"]!.GetValue<string>()),
                    $"WHAT: the preview came as {body}. WHY: the copy sends back the version of each mapping. HOW: answer both versions as strings.");
                Assert.That(levels.Select(level => level!["level"]!.GetValue<string>()), Is.EqualTo(TheLevelKeys),
                    $"WHAT: the preview came as {body}. WHY: the dialog lists the levels by stored key, the Team level first. HOW: answer the result per level in level order.");
                Assert.That(levels[0]!["types"]!.AsArray().Select(type => type!["name"]!.GetValue<string>()), Is.EqualTo(StoryBugTask),
                    $"WHAT: the preview came as {body}. WHY: the Team level lists the source's types in the source's order after the copy. HOW: answer each level's types as in the mapping read.");
                Assert.That(levels[0]!["types"]!.AsArray().Select(type => type!.AsObject().Select(member => member.Key)), Has.All.SupersetOf(TheNamesOfAType),
                    $"WHAT: the preview came as {body}. WHY: the dialog warns about a type on both levels. HOW: serialise each type with name and onBothLevels.");
                Assert.That(preview["removed"]!.AsArray().Select(removed => $"{removed!["level"]} {removed["type"]}"), Is.EqualTo(TeamSpike),
                    $"WHAT: the preview came as {body}. WHY: the dialog names the removed types by level. HOW: answer level and type of each removed type.");
                Assert.That(preview["removed"]!.AsArray().Select(removed => removed!.AsObject().Select(member => member.Key)), Has.All.SupersetOf(TheNamesOfARemovedType),
                    $"WHAT: the preview came as {body}. WHY: the dialog names the removed types by level. HOW: serialise each removed type with level and type.");
                Assert.That(preview["stopReading"]!.AsArray().Select(unit => unit!.AsObject().Select(member => member.Key)), Has.All.SupersetOf(TheNamesOfAStoppingUnit),
                    $"WHAT: the preview came as {body}. WHY: the copy sends back the units it was shown by level and id, and the dialog names them. HOW: serialise each unit with level, id, name and types.");
                Assert.That(preview["stopReading"]!.AsArray().Select(unit => $"{unit!["level"]} {unit["id"]} {unit["name"]}: {string.Join(", ", unit["types"]!.AsArray().Select(type => type!.GetValue<string>()))}").Order(),
                    Is.EquivalentTo(new[] { $"Team {opsTeam} Ops Team: Spike", $"Team {platformTeam} Platform Team: Spike" }),
                    $"WHAT: the preview came as {body}. WHY: both Teams tick the removed Spike. HOW: answer every unit that loses a type, by number, with the types it loses.");
                Assert.That(preview["leftWithNone"]!.AsArray().Select(unit => unit!.AsObject().Select(member => member.Key)), Has.All.SupersetOf(TheNamesOfAUnitLeftWithNone),
                    $"WHAT: the preview came as {body}. WHY: the dialog names the units that wait for a type. HOW: serialise each unit with level, id and name.");
                Assert.That(preview["leftWithNone"]!.AsArray().Select(unit => $"{unit!["level"]} {unit["id"]} {unit["name"]}"), Is.EqualTo(new[] { $"Team {opsTeam} Ops Team" }),
                    $"WHAT: the preview came as {body}. WHY: only Ops Team is left with no type. HOW: answer the units the copy leaves with none.");
                Assert.That(preview["alreadyTheSame"]!.GetValue<bool>(), Is.False,
                    $"WHAT: the preview came as {body}. WHY: the lists differ, and the dialog disables Copy only when nothing would change. HOW: answer alreadyTheSame as a boolean.");
            }
        }

        [Test]
        public async Task A_System_Admin_copies_the_mapping_with_the_versions_and_units_the_preview_named_and_is_answered_no_content()
        {
            var preview = await ThePreview(target, source);

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{target}/copies", CopyBodyOf(preview));
            var after = await TheMappingOf(target);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent),
                    $"WHAT: POST copies answered {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}. WHY: the copy dialog closes on success. HOW: answer 204 for a done copy.");
                Assert.That(TypesOnTheTeamLevel(after), Is.EqualTo(StoryBugTask),
                    $"WHAT: after the copy the Team level lists [{string.Join(", ", TypesOnTheTeamLevel(after))}]. WHY: the body names from, targetVersion, sourceVersion and the confirmed units by level and id. HOW: read them from the body and replace the level.");
            }
        }

        [Test]
        public async Task A_signed_in_user_who_is_no_admin_can_neither_preview_nor_copy_a_mapping()
        {
            var body = new { from = source, targetVersion = "any", sourceVersion = "any", confirmedUnits = Array.Empty<object>() };

            using var read = await Client.AsViewer().GetAsync($"/api/latest/connection-mappings/{target}/copy-preview?from={source}");
            using var copy = await Client.AsViewer().PostAsJsonAsync($"/api/latest/connection-mappings/{target}/copies", body);
            var after = await TheMappingOf(target);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a viewer's GET copy-preview answered {(int)read.StatusCode}. WHY: only a System Admin maps item types. HOW: guard the preview for System Admins.");
                Assert.That(copy.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a viewer's POST copies answered {(int)copy.StatusCode}. WHY: only a System Admin maps item types. HOW: guard the copy for System Admins.");
                Assert.That(TypesOnTheTeamLevel(after), Is.EqualTo(StorySpike), "WHAT: a viewer's copy changed the mapping. WHY: a refused write writes nothing. HOW: refuse before writing.");
            }
        }

        [Test]
        public async Task A_preview_of_a_source_connection_that_does_not_exist_is_answered_404_connection_not_found()
        {
            using var response = await Client.AsSystemAdmin().GetAsync($"/api/latest/connection-mappings/{target}/copy-preview?from={source + 1000}");

            await ThenTheRefusalIs(response, HttpStatusCode.NotFound, "connection-not-found");
        }

        [Test]
        public async Task A_copy_from_a_source_connection_that_does_not_exist_is_answered_404_connection_not_found()
        {
            using var response = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{target}/copies",
                new { from = source + 1000, targetVersion = "any", sourceVersion = "any", confirmedUnits = Array.Empty<object>() });

            await ThenTheRefusalIs(response, HttpStatusCode.NotFound, "connection-not-found");
        }

        [Test]
        public async Task A_preview_or_copy_between_Linear_connections_is_answered_400_connector_uses_no_item_types()
        {
            using var preview = await Client.AsSystemAdmin().GetAsync($"/api/latest/connection-mappings/{linearOne}/copy-preview?from={linearTwo}");
            using var copy = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{linearOne}/copies",
                new { from = linearTwo, targetVersion = "any", sourceVersion = "any", confirmedUnits = Array.Empty<object>() });

            await ThenTheRefusalIs(preview, HttpStatusCode.BadRequest, "connector-uses-no-item-types");
            await ThenTheRefusalIs(copy, HttpStatusCode.BadRequest, "connector-uses-no-item-types");
        }

        [TestCase("different tracker kind", 400, "different-tracker-kind")]
        [TestCase("the same connection", 400, "same-connection")]
        public async Task A_preview_or_copy_across_tracker_kinds_or_onto_itself_is_answered_400_with_its_code(string kind, int status, string code)
        {
            var from = kind == "the same connection" ? target : azureDevOps;

            using var preview = await Client.AsSystemAdmin().GetAsync($"/api/latest/connection-mappings/{target}/copy-preview?from={from}");
            using var copy = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{target}/copies",
                new { from, targetVersion = "any", sourceVersion = "any", confirmedUnits = Array.Empty<object>() });

            await ThenTheRefusalIs(preview, (HttpStatusCode)status, code);
            await ThenTheRefusalIs(copy, (HttpStatusCode)status, code);
        }

        [Test]
        public async Task A_copy_when_the_mapping_is_already_the_same_is_answered_409_mapping_already_the_same()
        {
            var first = await ThePreview(target, source);
            using (var done = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{target}/copies", CopyBodyOf(first)))
            {
                Assert.That(done.StatusCode, Is.EqualTo(HttpStatusCode.NoContent), $"Setting up the scenario: the first copy answered {(int)done.StatusCode}.");
            }

            var same = await ThePreview(target, source);
            using var response = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{target}/copies", CopyBodyOf(same));

            await ThenTheRefusalIs(response, HttpStatusCode.Conflict, "mapping-already-the-same");
        }

        [Test]
        public async Task A_copy_sent_with_an_outdated_version_is_answered_409_mapping_changed_meanwhile()
        {
            var outdated = await ThePreview(target, source);
            var version = outdated["targetVersion"]!.GetValue<string>();
            using (var added = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{target}/levels/Team/types", new { type = "Task", version }))
            {
                Assert.That(added.StatusCode, Is.EqualTo(HttpStatusCode.NoContent), $"Setting up the scenario: adding Task answered {(int)added.StatusCode}.");
            }

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{target}/copies", CopyBodyOf(outdated));
            var after = await TheMappingOf(target);

            await ThenTheRefusalIs(response, HttpStatusCode.Conflict, "mapping-changed-meanwhile");
            Assert.That(TypesOnTheTeamLevel(after), Is.EqualTo(StorySpikeTask), "WHAT: the refused copy changed the target. WHY: a refused write writes nothing. HOW: refuse before writing.");
        }

        private static object CopyBodyOf(JsonObject preview) => new
        {
            from = preview["sourceConnectionId"]!.GetValue<int>(),
            targetVersion = preview["targetVersion"]!.GetValue<string>(),
            sourceVersion = preview["sourceVersion"]!.GetValue<string>(),
            confirmedUnits = preview["stopReading"]!.AsArray().Select(unit => new { level = unit!["level"]!.GetValue<string>(), id = unit["id"]!.GetValue<int>() }).ToArray(),
        };

        private async Task<JsonObject> ThePreview(int to, int from)
        {
            using var response = await Client.AsSystemAdmin().GetAsync($"/api/latest/connection-mappings/{to}/copy-preview?from={from}");
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"WHAT: GET copy-preview answered {(int)response.StatusCode} {body}. WHY: a copy is decided on its preview. HOW: answer the preview for two connections to the same kind of tracker.");
            return JsonNode.Parse(body)!.AsObject();
        }

        private static async Task ThenTheRefusalIs(HttpResponseMessage response, HttpStatusCode status, string code)
        {
            var body = await response.Content.ReadAsStringAsync();
            var problem = string.IsNullOrWhiteSpace(body) || !body.TrimStart().StartsWith('{') ? null : JsonNode.Parse(body);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(status), $"WHAT: the request answered {(int)response.StatusCode} {body}. WHY: a caller tells this refusal from success and other refusals. HOW: answer {(int)status}.");
                Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo(code), $"WHAT: the refusal carries code {problem?["code"]?.ToJsonString() ?? "none"}. WHY: the dialog and the clients tell refusals apart by code. HOW: set code {code}.");
                Assert.That(problem?["detail"]?.GetValue<string>(), Is.Not.Null.And.Not.Empty, $"WHAT: the refusal reads {body}. WHY: the person learns what went wrong and what to do. HOW: say what, why and how in detail.");
            }
        }

        private async Task<JsonObject> TheMappingOf(int connection)
        {
            using var response = await Client.AsViewer().GetAsync($"/api/latest/connection-mappings/{connection}");
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"WHAT: GET connection-mappings/{connection} answered {(int)response.StatusCode} {body}. WHY: the tab reads the mapping before every write. HOW: answer the mapping of a stored connection.");
            return JsonNode.Parse(body)!.AsObject();
        }

        private static string[] TypesOnTheTeamLevel(JsonObject mapping)
            => [.. mapping["levels"]!.AsArray().First(level => level!["level"]!.GetValue<string>() == "Team")!["types"]!.AsArray().Select(type => type!["name"]!.GetValue<string>())];

        private static WorkTrackingSystemConnection AConnection(WorkTrackingSystems system, string name)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(system);
            connection.Name = name;
            return connection;
        }

        private static Team ATeam(string name, int connectionId, List<string> types) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = $"project = {name.Replace(' ', '_').ToUpperInvariant()}",
            WorkItemTypes = types,
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            ThroughputHistory = 30,
        };
    }
}
