using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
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
    /// What a browser reads from the levels route: any signed-in user, not only an admin, gets the levels in their
    /// order with the names the Levels box shows, under both API versions; a signed-out caller is turned away; and
    /// before the start-up step has built the levels the route answers 503 with the code levels-not-built, never an
    /// empty list that would read as an organization without levels. Every address and answer that names a level uses
    /// its number, 1 for the Teams and 2 for the level above; a number nobody has and a word are no level and answer 404.
    /// </summary>
    public class LevelsWireContractTest : WireContractTest
    {
        private static readonly int?[] TheOrdinals = [1, 2];

        private const string Jira = "letpeoplework.atlassian.net";

        private const string Squads = "Squad · Squads / Task · Tasks";

        private static readonly string[] TheLevelNumbers = ["1", "2"];

        private static readonly string[] JustLevelOne = ["1"];

        private static readonly string[] TheCrewOnLevelOne = ["Roadmap Crew on level 1"];

        private static readonly string[] TheSeededNames = ["Team · Teams / Work Item · Work Items", "Portfolio · Portfolios / Feature · Features"];

        private static readonly string[] TheNamesOfALevel = ["level", "ordinal", "unitSingular", "unitPlural", "itemSingular", "itemPlural"];

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged).WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ =>
                {
                    var licence = new Mock<ILicenseService>();
                    licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
                    return licence.Object;
                });
            }));

        [TestCase("/api/latest/levels")]
        [TestCase("/api/v1/levels")]
        public async Task A_signed_in_user_who_is_no_admin_reads_the_two_levels_in_their_order(string route)
        {
            await GivenTheApplicationHasStarted();

            using var response = await Client.AsViewer().GetAsync(route);
            var body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"WHAT: GET {route} answered {(int)response.StatusCode} {body} to a signed-in viewer. WHY: the Levels box shows every signed-in user the structure Lighthouse holds. HOW: add GET levels on the levels controller under both versions, signed-in only.");
            var levels = JsonNode.Parse(body) as JsonArray;
            Assert.That(levels, Is.Not.Null, $"WHAT: GET {route} answered {body}. WHY: the browser parses the levels as a list. HOW: answer the levels as a JSON array.");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(levels!.Select(level => level!["ordinal"]?.GetValue<int>()), Is.EqualTo(TheOrdinals),
                    $"WHAT: the levels came as {body}. WHY: an installation holds two levels and the box lists them by number. HOW: answer them in ordinal order.");
                Assert.That(levels.Select(level => AsWritten(level!["level"])), Is.EqualTo(TheLevelNumbers),
                    $"WHAT: the levels came as {body}. WHY: later writes address a level by the number the read gives, never by a word people can rename. HOW: answer each level's number as level.");
                Assert.That(levels.Select(level => level!.AsObject().Select(member => member.Key)), Has.All.SupersetOf(TheNamesOfALevel),
                    $"WHAT: the levels came as {body}. WHY: the browser reads level, ordinal and the four names of each level. HOW: serialise the level views with those names.");
                Assert.That(levels.Select(level => $"{level!["unitSingular"]} · {level["unitPlural"]} / {level["itemSingular"]} · {level["itemPlural"]}"),
                    Is.EqualTo(TheSeededNames),
                    $"WHAT: the levels came as {body}. WHY: a fresh install names its levels with the seeded words, which the box shows. HOW: answer the names the levels hold.");
            }
        }

        [Test]
        public async Task A_signed_out_caller_is_turned_away()
        {
            await GivenTheApplicationHasStarted();

            using var response = await Client.AsAnonymous().GetAsync("/api/latest/levels");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized).Or.EqualTo(HttpStatusCode.Forbidden),
                $"WHAT: GET levels answered {(int)response.StatusCode} to a signed-out caller. WHY: the levels are for signed-in users. HOW: mark the route signed-in only.");
        }

        [Test]
        public async Task Before_the_levels_are_built_the_read_is_answered_503_levels_not_built()
        {
            await GivenTheLevelsAreNotBuilt();

            using var response = await Client.AsViewer().GetAsync("/api/latest/levels");
            var body = await response.Content.ReadAsStringAsync();
            var problem = string.IsNullOrWhiteSpace(body) || !body.TrimStart().StartsWith('{') ? null : JsonNode.Parse(body);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable),
                    $"WHAT: GET levels before the levels are built answered {(int)response.StatusCode} {body}. WHY: the box must show its failure look, not an organization with no levels. HOW: answer the not-built read 503.");
                Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo("levels-not-built"),
                    $"WHAT: the refusal carries code {problem?["code"]?.ToJsonString() ?? "none"}. WHY: a caller tells this refusal from others by its code. HOW: set code levels-not-built with a message saying the start-up step builds the levels.");
            }
        }

        [Test]
        public async Task A_System_Admin_renames_the_first_level_by_its_number_and_the_other_keeps_its_names()
        {
            await GivenTheApplicationHasStarted();

            using var response = await Client.AsSystemAdmin().PutAsJsonAsync("/api/latest/levels/1/names", TheSquadWords);
            var body = await response.Content.ReadAsStringAsync();
            var names = await TheNamesOfTheLevels();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent),
                    $"WHAT: PUT levels/1/names answered {(int)response.StatusCode} {body}. WHY: level 1 is the level where the work is done, and a rename addresses it by that number. HOW: take the number in the route and rename the level it names.");
                Assert.That(names, Is.EqualTo(new[] { Squads, TheSeededNames[1] }),
                    $"WHAT: the levels read {string.Join(" | ", names)} after the rename. WHY: only level 1 is renamed. HOW: rename the level the number names and leave the other as it was.");
            }
        }

        [Test]
        public async Task A_System_Admin_removes_the_level_above_by_its_number()
        {
            await GivenTheApplicationHasStarted();

            using var response = await Client.AsSystemAdmin().DeleteAsync("/api/latest/levels/2");
            var body = await response.Content.ReadAsStringAsync();
            var levels = await TheLevelsRead();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent),
                    $"WHAT: DELETE levels/2 answered {(int)response.StatusCode} {body}. WHY: level 2 is the level above, which an admin without units on it can remove. HOW: take the number in the route and remove the level it names.");
                Assert.That(levels.Select(level => AsWritten(level!["level"])), Is.EqualTo(JustLevelOne),
                    $"WHAT: the levels read {levels.ToJsonString()} after the removal. WHY: only the level where the work is done is left. HOW: remove level 2 and keep level 1.");
            }
        }

        [TestCase("0")]
        [TestCase("99")]
        [TestCase("Team")]
        [TestCase("Portfolio")]
        public async Task Renaming_an_address_that_is_no_level_answers_404_and_changes_no_name(string address)
        {
            await GivenTheApplicationHasStarted();

            using var response = await Client.AsSystemAdmin().PutAsJsonAsync($"/api/latest/levels/{address}/names", TheSquadWords);
            var names = await TheNamesOfTheLevels();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound),
                    $"WHAT: PUT levels/{address}/names answered {(int)response.StatusCode}. WHY: only the numbers 1 and 2 name a level; a word people can rename is no level. HOW: answer 404 for any address that is no level number.");
                Assert.That(names, Is.EqualTo(TheSeededNames),
                    $"WHAT: the levels read {string.Join(" | ", names)} after the refused rename. WHY: a refused rename changes nothing. HOW: rename only when the address names a level.");
            }
        }

        [TestCase("0")]
        [TestCase("99")]
        [TestCase("Team")]
        [TestCase("Portfolio")]
        public async Task Removing_an_address_that_is_no_level_answers_404_and_keeps_both_levels(string address)
        {
            await GivenTheApplicationHasStarted();

            using var response = await Client.AsSystemAdmin().DeleteAsync($"/api/latest/levels/{address}");
            var levels = await TheLevelsRead();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound),
                    $"WHAT: DELETE levels/{address} answered {(int)response.StatusCode}. WHY: only the numbers 1 and 2 name a level; a word people can rename is no level. HOW: answer 404 for any address that is no level number.");
                Assert.That(levels, Has.Count.EqualTo(2),
                    $"WHAT: the levels read {levels.ToJsonString()} after the refused removal. WHY: a refused removal changes nothing. HOW: remove a level only when the address names one.");
            }
        }

        [Test]
        public async Task A_connection_mapping_names_its_levels_by_number_and_its_readers_by_the_number_of_their_level()
        {
            var jira = await GivenAJiraConnectionWithTwoTeams();

            using var mappingResponse = await Client.AsViewer().GetAsync($"/api/latest/connection-mappings/{jira}");
            var mappingBody = await mappingResponse.Content.ReadAsStringAsync();
            using var readersResponse = await Client.AsSystemAdmin().GetAsync($"/api/latest/connection-mappings/{jira}/levels/1/readers?type=Story");
            var readersBody = await readersResponse.Content.ReadAsStringAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mappingResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: GET the mapping answered {(int)mappingResponse.StatusCode} {mappingBody}. WHY: every signed-in user reads it. HOW: answer the mapping.");
                Assert.That(JsonNode.Parse(mappingBody)!["levels"]!.AsArray().Select(level => AsWritten(level!["level"])), Is.EqualTo(TheLevelNumbers),
                    $"WHAT: the mapping came as {mappingBody}. WHY: its levels are named by number, as the routes to change them are. HOW: answer each level's number as level.");
                Assert.That(readersResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                    $"WHAT: GET levels/1/readers answered {(int)readersResponse.StatusCode} {readersBody}. WHY: level 1 is the Team level and the removal dialog asks who reads a type there. HOW: take the number in the route.");
                Assert.That(JsonNode.Parse(readersBody)!.AsArray().Select(reader => AsWritten(reader!["level"])), Is.EqualTo(JustLevelOne),
                    $"WHAT: the readers came as {readersBody}. WHY: a reader names its unit by the number of its level, which the removal sends back. HOW: answer the level's number as level.");
            }
        }

        [TestCase("99")]
        [TestCase("Team")]
        public async Task Asking_who_reads_a_type_on_an_address_that_is_no_level_answers_404(string address)
        {
            var jira = await GivenAJiraConnectionWithTwoTeams();

            using var response = await Client.AsSystemAdmin().GetAsync($"/api/latest/connection-mappings/{jira}/levels/{address}/readers?type=Story");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound),
                $"WHAT: GET levels/{address}/readers answered {(int)response.StatusCode}. WHY: only the numbers 1 and 2 name a level, and a level nobody has is not found, never a bad request or an empty list. HOW: answer 404 for any address that is no level number.");
        }

        [TestCase("99")]
        [TestCase("Team")]
        public async Task Adding_a_type_on_an_address_that_is_no_level_answers_404_and_leaves_the_mapping_as_it_was(string address)
        {
            var jira = await GivenAJiraConnectionWithTwoTeams();
            var before = await TheMappingOf(jira);

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync(
                $"/api/latest/connection-mappings/{jira}/levels/{address}/types",
                new { type = "Task", version = before["version"]!.GetValue<string>() });
            var after = await TheMappingOf(jira);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound),
                    $"WHAT: POST levels/{address}/types answered {(int)response.StatusCode}. WHY: only the numbers 1 and 2 name a level. HOW: answer 404 for any address that is no level number.");
                Assert.That(after.ToJsonString(), Is.EqualTo(before.ToJsonString()),
                    $"WHAT: the mapping read {after.ToJsonString()} after the refused add. WHY: a refused add changes nothing. HOW: add a type only when the address names a level.");
            }
        }

        [Test]
        public async Task The_data_freshness_of_each_level_is_read_and_changed_by_the_number_of_the_level()
        {
            await GivenTheApplicationHasStarted();
            var before = await TheFreshnessRead();

            using var response = await Client.AsSystemAdmin().PutAsJsonAsync("/api/latest/appsettings/DataFreshness", new { levelId = 2, maxAgeMinutes = 600 });
            var after = await TheFreshnessRead();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before.Select(entry => AsWritten(entry!["levelId"])), Is.EqualTo(TheLevelNumbers),
                    $"WHAT: the data freshness read {before.ToJsonString()}. WHY: each value names its level by number. HOW: answer each level's number as levelId.");
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                    $"WHAT: PUT data freshness for level 2 answered {(int)response.StatusCode}. WHY: the Refresh settings save a value by the number of its level. HOW: take levelId as a number.");
                Assert.That(after.Select(entry => $"{AsWritten(entry!["levelId"])}={AsWritten(entry["maxAgeMinutes"])}"),
                    Is.EqualTo(new[] { $"1={AsWritten(before[0]!["maxAgeMinutes"])}", "2=600" }),
                    $"WHAT: the data freshness read {after.ToJsonString()} after the save. WHY: only level 2 changed. HOW: save the value of the level the number names.");
            }
        }

        [TestCase("\"Team\"")]
        [TestCase("99")]
        public async Task A_data_freshness_for_a_word_or_a_level_nobody_has_is_refused_with_400_and_changes_nothing(string levelId)
        {
            await GivenTheApplicationHasStarted();
            var before = await TheFreshnessRead();

            using var content = new StringContent($"{{\"levelId\": {levelId}, \"maxAgeMinutes\": 600}}", System.Text.Encoding.UTF8, "application/json");
            using var response = await Client.AsSystemAdmin().PutAsync("/api/latest/appsettings/DataFreshness", content);
            var after = await TheFreshnessRead();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                    $"WHAT: PUT data freshness for {levelId} answered {(int)response.StatusCode}. WHY: the body names the level, and only 1 and 2 are levels; the word is no longer one. HOW: keep answering 400 for a level that is not a number someone has.");
                Assert.That(after.ToJsonString(), Is.EqualTo(before.ToJsonString()),
                    $"WHAT: the data freshness read {after.ToJsonString()} after the refusal. WHY: a refused save changes nothing. HOW: save only when the body names a level.");
            }
        }

        [Test]
        public async Task The_upgrade_notes_name_the_level_of_a_unit_that_reads_no_types_by_its_number()
        {
            await GivenAJiraConnectionWithTwoTeams();

            using var response = await Client.AsSystemAdmin().GetAsync("/api/latest/levels/upgrade-notes");
            var body = await response.Content.ReadAsStringAsync();

            var lines = (JsonNode.Parse(body)!["needsItemTypes"] as JsonArray ?? []).Select(line => $"{line!["unitName"]} on level {AsWritten(line["level"])}").ToList();
            Assert.That(lines, Is.EqualTo(TheCrewOnLevelOne),
                $"WHAT: the upgrade notes came as {body}. WHY: the box links a unit's settings by the number of its level. HOW: answer the unit's level number as level.");
        }

        private static readonly object TheSquadWords = new { unitSingular = "Squad", unitPlural = "Squads", itemSingular = "Task", itemPlural = "Tasks" };

        private static string AsWritten(JsonNode? node) => node?.ToJsonString() ?? "missing";

        private async Task<JsonArray> TheLevelsRead()
        {
            using var response = await Client.AsViewer().GetAsync("/api/latest/levels");
            return (JsonArray)JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        }

        private async Task<List<string>> TheNamesOfTheLevels()
            => (await TheLevelsRead()).Select(level => $"{level!["unitSingular"]} · {level["unitPlural"]} / {level["itemSingular"]} · {level["itemPlural"]}").ToList();

        private async Task<JsonArray> TheFreshnessRead()
        {
            using var response = await Client.AsSystemAdmin().GetAsync("/api/latest/appsettings/DataFreshness");
            return (JsonArray)JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        }

        private async Task<JsonObject> TheMappingOf(int connectionId)
        {
            using var response = await Client.AsViewer().GetAsync($"/api/latest/connection-mappings/{connectionId}");
            return (JsonObject)JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        }

        private async Task<int> GivenAJiraConnectionWithTwoTeams()
        {
            int jira;
            using (var scope = NewScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
                connection.Name = Jira;
                dbContext.WorkTrackingSystemConnections.Add(connection);
                await dbContext.SaveChangesAsync();

                dbContext.Teams.AddRange(ATeam("Team A", connection.Id, ["Story", "Bug"], needsItemTypes: false), ATeam("Roadmap Crew", connection.Id, [], needsItemTypes: true));
                await dbContext.SaveChangesAsync();
                jira = connection.Id;
            }

            await GivenTheApplicationHasStarted();
            return jira;
        }

        private static Team ATeam(string name, int connectionId, List<string> types, bool needsItemTypes) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = $"project = {name.Replace(' ', '_').ToUpperInvariant()}",
            WorkItemTypes = types,
            NeedsItemTypes = needsItemTypes,
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            ThroughputHistory = 30,
        };

        private async Task GivenTheApplicationHasStarted()
        {
            using var scope = NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task GivenTheLevelsAreNotBuilt()
        {
            using var scope = NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            Assert.That(read, Is.InstanceOf<StructureRead.NotMigrated>(),
                $"Setting up the scenario: the scenario's fresh database already holds levels ({read}), so it cannot show the answer before they are built.");
        }
    }
}
