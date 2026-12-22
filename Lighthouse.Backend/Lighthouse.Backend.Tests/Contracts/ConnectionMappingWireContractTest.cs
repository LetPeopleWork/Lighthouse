using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What the Connection mapping tab and the separately released clients read and send on the wire: any signed-in
    /// user reads a connection's mapping with its levels, types, unit counts and version; a System Admin reads who ticks
    /// a type, adds a type and removes one for the units they confirmed; the refusals carry codes a caller tells apart;
    /// and a signed-in user who is no admin cannot change a mapping.
    ///
    /// The installation is an upgraded one: a Jira connection whose Team level lists Story, Bug, Spike from Team A
    /// (Story, Bug, Spike) and Team B (Spike), and whose Portfolio level lists Epic; a Linear connection holds no unit.
    /// </summary>
    public class ConnectionMappingWireContractTest : WireContractTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private static readonly string[] TheNamesOfAMapping = ["connectionId", "usesItemTypes", "version", "levels"];

        private static readonly string[] TheNamesOfALevel = ["level", "unitCount", "types"];

        private static readonly string[] TheNamesOfAType = ["name", "onBothLevels"];

        private static readonly string[] TheNamesOfAReader = ["level", "id", "name"];

        private static readonly string[] TheNamesOfAProposedLevel = ["level", "types"];

        private static readonly string[] StoryOnly = ["Story"];

        private static readonly string[] JiraProposal = ["1:Story,Bug", "2:Epic"];

        private static readonly object StoryOnTeamsEpicAbove = new { levels = new[] { new { level = 1, types = StoryOnly }, new { level = 2, types = new[] { "Epic" } } } };

        private static readonly object StoryOnTeamsEpicOnAMissingLevel = new { levels = new[] { new { level = 1, types = StoryOnly }, new { level = 99, types = new[] { "Epic" } } } };

        private static readonly object TaskOnTeams = new { levels = new[] { new { level = 1, types = new[] { "Task" } } } };

        private static readonly string[] TheLevelNumbers = ["1", "2"];

        private static readonly string[] TheNamesOfAMappedOnEntry = ["level", "mappedOn"];

        private static readonly string[] StoryBugSpike = ["Story", "Bug", "Spike"];

        private static readonly string[] StoryBugSpikeTask = ["Story", "Bug", "Spike", "Task"];

        private static readonly string[] StoryBug = ["Story", "Bug"];

        private static readonly string[] TheDefaultsOfTheTeams = ["parentSources", "estimation"];

        private static readonly string[] TheDefaultsOfThePortfolios = ["parentSources", "estimation", "dependencyField", "sizeEstimateField", "featureOwnerField"];

        private static readonly string[] TrackerParentOnly = ["TrackerParent"];

        private int jira;

        private int linear;

        private int teamA;

        private int teamB;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged);

        [SetUp]
        public async Task AnUpgradedJiraConnectionHoldsTwoTeams()
        {
            using (var scope = NewScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var jiraConnection = AConnection(WorkTrackingSystems.Jira, Jira);
                var linearConnection = AConnection(WorkTrackingSystems.Linear, "linear.app/letpeoplework");
                dbContext.WorkTrackingSystemConnections.AddRange(jiraConnection, linearConnection);
                await dbContext.SaveChangesAsync();

                var teams = new[] { ATeam("Team A", jiraConnection.Id, ["Story", "Bug", "Spike"]), ATeam("Team B", jiraConnection.Id, ["Spike"]) };
                dbContext.Teams.AddRange(teams);
                await dbContext.SaveChangesAsync();
                (jira, linear, teamA, teamB) = (jiraConnection.Id, linearConnection.Id, teams[0].Id, teams[1].Id);
            }

            using (var scope = NewScope())
            {
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }
        }

        [TestCase("/api/latest/connection-mappings/{0}")]
        [TestCase("/api/v1/connection-mappings/{0}")]
        public async Task A_signed_in_user_who_is_no_admin_reads_a_connections_mapping_by_level(string route)
        {
            var path = string.Format(System.Globalization.CultureInfo.InvariantCulture, route, jira);

            using var response = await Client.AsViewer().GetAsync(path);
            var body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"WHAT: GET {path} answered {(int)response.StatusCode} {body} to a signed-in viewer. WHY: the unit forms of every signed-in user offer the mapped types. HOW: answer the mapping to any signed-in user.");
            var mapping = JsonNode.Parse(body)!.AsObject();
            var levels = mapping["levels"]!.AsArray();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(mapping.Select(member => member.Key), Is.SupersetOf(TheNamesOfAMapping),
                    $"WHAT: the mapping came as {body}. WHY: the tab and the clients read connectionId, usesItemTypes, version and levels. HOW: serialise the mapping with those names.");
                Assert.That(mapping["connectionId"]!.GetValue<int>(), Is.EqualTo(jira), $"WHAT: the mapping came as {body}. WHY: a caller matches the mapping to its connection. HOW: answer the connection's id.");
                Assert.That(mapping["usesItemTypes"]!.GetValue<bool>(), Is.True, $"WHAT: the mapping came as {body}. WHY: Jira uses item types. HOW: answer usesItemTypes as a boolean.");
                Assert.That(mapping["version"]!.GetValue<string>(), Is.Not.Empty, $"WHAT: the mapping came as {body}. WHY: every write sends the version back. HOW: answer the version as a string.");
                Assert.That(levels.Select(level => level!["level"]!.ToJsonString()), Is.EqualTo(TheLevelNumbers),
                    $"WHAT: the mapping came as {body}. WHY: writes address a level by the number the read gives, the Team level first. HOW: answer each level's number as level.");
                Assert.That(levels.Select(level => level!.AsObject().Select(member => member.Key)), Has.All.SupersetOf(TheNamesOfALevel),
                    $"WHAT: the mapping came as {body}. WHY: the tab reads level, unitCount and types of each level. HOW: serialise the levels with those names.");
                Assert.That(levels[0]!["unitCount"]!.GetValue<int>(), Is.EqualTo(2), $"WHAT: the mapping came as {body}. WHY: the add dialog says how many Teams could read a type. HOW: answer unitCount as a number.");
                Assert.That(levels[0]!["types"]!.AsArray().Select(type => type!.AsObject().Select(member => member.Key)), Has.All.SupersetOf(TheNamesOfAType),
                    $"WHAT: the mapping came as {body}. WHY: each chip reads its name and whether it sits on both levels. HOW: serialise the types with name and onBothLevels.");
                Assert.That(TypesOnTheTeamLevel(mapping), Is.EqualTo(StoryBugSpike), $"WHAT: the mapping came as {body}. WHY: the chips show the list in its order. HOW: answer the types in list order.");
            }
        }

        [Test]
        public async Task A_System_Admin_reads_who_ticks_a_type_by_level_id_and_name()
        {
            using var response = await Client.AsSystemAdmin().GetAsync($"/api/latest/connection-mappings/{jira}/levels/1/readers?type=Spike");
            var body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"WHAT: GET readers answered {(int)response.StatusCode} {body}. WHY: the removal dialog names the units that stop reading the type. HOW: answer the readers to a System Admin.");
            var readers = JsonNode.Parse(body)!.AsArray();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(readers.Select(reader => reader!.AsObject().Select(member => member.Key)), Has.All.SupersetOf(TheNamesOfAReader),
                    $"WHAT: the readers came as {body}. WHY: the dialog names each reader and the removal sends it back by level and id. HOW: serialise each reader with level, id and name.");
                Assert.That(readers.Select(reader => $"{reader!["level"]} {reader["id"]} {reader["name"]}"), Is.EqualTo(new[] { $"1 {teamA} Team A", $"1 {teamB} Team B" }),
                    $"WHAT: the readers came as {body}. WHY: both Teams tick Spike. HOW: answer every Team that ticks it, by number.");
            }
        }

        [Test]
        public async Task A_System_Admin_adds_a_type_and_is_answered_no_content()
        {
            var version = await TheVersionOf(jira);

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{jira}/levels/1/types", new { type = "Task", version });
            var after = await TheMappingOf(jira);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent),
                    $"WHAT: POST types answered {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}. WHY: the add dialog closes on success. HOW: answer 204 for a done add.");
                Assert.That(TypesOnTheTeamLevel(after), Is.EqualTo(StoryBugSpikeTask), $"WHAT: after the add the Team level lists [{string.Join(", ", TypesOnTheTeamLevel(after))}]. WHY: the body names type and version. HOW: read type and version from the body.");
            }
        }

        [Test]
        public async Task A_System_Admin_removes_a_type_for_the_units_confirmed_and_is_answered_no_content()
        {
            var version = await TheVersionOf(jira);
            var confirmedUnits = new[] { new { level = 1, id = teamA }, new { level = 1, id = teamB } };

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{jira}/levels/1/removals", new { type = "Spike", version, confirmedUnits });
            var after = await TheMappingOf(jira);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent),
                    $"WHAT: POST removals answered {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}. WHY: the removal dialog closes on success. HOW: answer 204 for a done removal.");
                Assert.That(TypesOnTheTeamLevel(after), Is.EqualTo(StoryBug), $"WHAT: after the removal the Team level lists [{string.Join(", ", TypesOnTheTeamLevel(after))}]. WHY: the body names type, version and the confirmed units by level and id. HOW: read them from the body.");
            }
        }

        [Test]
        public async Task Adding_a_type_already_on_the_level_is_answered_409_item_type_already_on_level()
        {
            var version = await TheVersionOf(jira);

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{jira}/levels/1/types", new { type = "bug", version });

            await ThenTheRefusalIs(response, HttpStatusCode.Conflict, "item-type-already-on-level");
        }

        [Test]
        public async Task A_removal_sent_with_an_outdated_version_is_answered_409_mapping_changed_meanwhile()
        {
            var outdated = await TheVersionOf(jira);
            using (var added = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{jira}/levels/1/types", new { type = "Task", version = outdated }))
            {
                Assert.That(added.StatusCode, Is.EqualTo(HttpStatusCode.NoContent), $"Setting up the scenario: adding Task answered {(int)added.StatusCode}.");
            }

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{jira}/levels/1/removals",
                new { type = "Bug", version = outdated, confirmedUnits = new[] { new { level = 1, id = teamA } } });

            await ThenTheRefusalIs(response, HttpStatusCode.Conflict, "mapping-changed-meanwhile");
        }

        [Test]
        public async Task Adding_a_type_to_a_Linear_connection_is_answered_400_connector_uses_no_item_types()
        {
            var version = await TheVersionOf(linear);

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{linear}/levels/1/types", new { type = "Issue", version });

            await ThenTheRefusalIs(response, HttpStatusCode.BadRequest, "connector-uses-no-item-types");
        }

        [Test]
        public async Task Adding_a_type_to_a_level_a_ServiceNow_connection_cannot_fill_is_refused_naming_the_tracker_and_its_highest_level()
        {
            var serviceNow = await AServiceNowConnectionIsAdded();
            var version = await TheVersionOf(serviceNow);

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync($"/api/latest/connection-mappings/{serviceNow}/levels/2/types", new { type = "Change", version });
            var body = await response.Content.ReadAsStringAsync();
            var problem = body.TrimStart().StartsWith('{') ? JsonNode.Parse(body) : null;
            var detail = problem?["detail"]?.GetValue<string>() ?? string.Empty;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict),
                    $"WHAT: adding a type to the level above the Teams of a ServiceNow connection answered {(int)response.StatusCode} {body}. WHY: ServiceNow fills the Team level only. HOW: refuse the write with 409 Conflict, like the other refusals of a write the current state forbids.");
                Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo("level-not-filled-by-connector"),
                    $"WHAT: the refusal reads {body}. WHY: the tab and the clients tell this refusal apart by its code. HOW: set code level-not-filled-by-connector.");
                Assert.That(detail, Does.Contain("ServiceNow").And.Contain("Team"),
                    $"WHAT: the refusal says '{detail}'. WHY: the admin learns which tracker cannot fill the level and the highest level it fills. HOW: name the tracker and that level by its word.");
            }
        }

        [Test]
        public async Task A_signed_in_user_who_is_no_admin_reads_the_proposed_types_of_a_tracker_by_level_number()
        {
            using var response = await Client.AsViewer().GetAsync("/api/latest/connection-mappings/proposals?tracker=Jira");
            var body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"WHAT: GET proposals answered {(int)response.StatusCode} {body} to a signed-in viewer. WHY: the create-connection wizard asks for the proposal of the chosen tracker. HOW: answer the proposal to any signed-in user.");
            var levels = JsonNode.Parse(body)!.AsArray();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(levels.Select(level => level!.AsObject().Select(member => member.Key)), Has.All.SupersetOf(TheNamesOfAProposedLevel),
                    $"WHAT: the proposal came as {body}. WHY: the wizard reads the level number and the types of each row. HOW: serialise each level with level and types.");
                Assert.That(levels.Select(level => $"{level!["level"]}:{string.Join(",", level["types"]!.AsArray().Select(type => type!.GetValue<string>()))}"), Is.EqualTo(JiraProposal),
                    $"WHAT: the proposal came as {body}. WHY: a Jira connection starts with Story and Bug where the work is done and Epic above, addressed by level number. HOW: answer the levels in place order, by number.");
            }
        }

        [Test]
        public async Task A_signed_in_user_who_is_no_admin_reads_which_connections_map_each_level()
        {
            using var response = await Client.AsViewer().GetAsync("/api/latest/levels/mapped-on");
            var body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"WHAT: GET levels/mapped-on answered {(int)response.StatusCode} {body} to a signed-in viewer. WHY: the Levels table asks which connections map each level to mark the ones nobody maps. HOW: answer the read to any signed-in user.");
            var levels = JsonNode.Parse(body)!.AsArray();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(levels.Select(level => level!["level"]!.ToJsonString()), Is.EqualTo(TheLevelNumbers),
                    $"WHAT: the answer came as {body}. WHY: the table matches each entry to a level by its number. HOW: answer one entry for each held level, by level number.");
                Assert.That(levels.Select(level => level!.AsObject().Select(member => member.Key)), Has.All.SupersetOf(TheNamesOfAMappedOnEntry),
                    $"WHAT: the answer came as {body}. WHY: the table reads the level and the names of the connections that map it. HOW: serialise each entry with level and mappedOn.");
                Assert.That(levels.Select(level => level!["mappedOn"]!.AsArray().Count), Has.Some.GreaterThan(0),
                    $"WHAT: the answer came as {body}. WHY: the stored Jira connection lists types on the Team level, so that level is mapped. HOW: name every connection that maps the level.");
            }
        }

        [Test]
        public async Task A_proposal_asked_for_without_a_tracker_is_answered_400()
        {
            using var response = await Client.AsViewer().GetAsync("/api/latest/connection-mappings/proposals");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                $"WHAT: GET proposals without a tracker answered {(int)response.StatusCode}. WHY: each tracker proposes its own types, so a missing one must not read as the first tracker. HOW: refuse a missing or unknown tracker with 400.");
        }

        [Test]
        public async Task A_System_Admin_stores_the_starting_types_of_a_new_connection_and_is_answered_no_content()
        {
            var connection = await AJiraConnectionWithNothingStored();

            using var response = await Client.AsSystemAdmin().PutAsJsonAsync($"/api/latest/connection-mappings/{connection}/starting-types",
                StoryOnTeamsEpicAbove);
            var after = await TheMappingOf(connection);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent),
                    $"WHAT: PUT starting-types answered {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}. WHY: the wizard finishes when the types are stored. HOW: answer 204 for stored lists; the body names levels with level and types.");
                Assert.That(TypesOnTheTeamLevel(after), Is.EqualTo(StoryOnly), $"WHAT: after the write the Team level lists [{string.Join(", ", TypesOnTheTeamLevel(after))}]. WHY: the admin kept Story only. HOW: store the lists of the body.");
            }
        }

        [Test]
        public async Task A_starting_write_over_stored_lists_is_answered_409_mapping_changed_meanwhile()
        {
            using var response = await Client.AsSystemAdmin().PutAsJsonAsync($"/api/latest/connection-mappings/{jira}/starting-types",
                TaskOnTeams);

            await ThenTheRefusalIs(response, HttpStatusCode.Conflict, "mapping-changed-meanwhile");
        }

        [Test]
        public async Task A_starting_write_naming_a_level_that_is_not_held_is_answered_404_naming_that_level_and_not_the_first()
        {
            var connection = await AJiraConnectionWithNothingStored();

            using var response = await Client.AsSystemAdmin().PutAsJsonAsync($"/api/latest/connection-mappings/{connection}/starting-types", StoryOnTeamsEpicOnAMissingLevel);
            var body = await response.Content.ReadAsStringAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), $"WHAT: a write naming level 99 answered {(int)response.StatusCode} {body}. WHY: a level that is not held cannot take a list. HOW: answer 404 level-not-found.");
                Assert.That(JsonNode.Parse(body)!["detail"]!.GetValue<string>(), Does.Contain("level 99"),
                    $"WHAT: the refusal reads {body}. WHY: the admin must learn which level is missing, not the first one named. HOW: name the offending level in the detail.");
            }
        }

        [Test]
        public async Task A_signed_in_user_who_is_no_admin_cannot_store_starting_types()
        {
            var connection = await AJiraConnectionWithNothingStored();

            using var response = await Client.AsViewer().PutAsJsonAsync($"/api/latest/connection-mappings/{connection}/starting-types",
                TaskOnTeams);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden),
                $"WHAT: a viewer's PUT starting-types answered {(int)response.StatusCode}. WHY: only a System Admin maps item types. HOW: guard the write for System Admins.");
        }

        [Test]
        public async Task A_signed_in_user_reads_each_levels_defaults_leaving_out_what_the_level_does_not_hold()
        {
            var mapping = await TheMappingOf(jira);

            var teams = LevelOf(mapping, 1);
            var portfolios = LevelOf(mapping, 2);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams["defaults"]?.AsObject().Select(member => member.Key) ?? [], Is.EquivalentTo(TheDefaultsOfTheTeams),
                    $"WHAT: the Team level's defaults came as {teams.ToJsonString()}. WHY: the tab shows a row for each setting the level holds and none for the others. HOW: write parentSources and estimation, null when not set, and leave out what the level does not hold.");
                Assert.That(portfolios["defaults"]?.AsObject().Select(member => member.Key) ?? [], Is.EquivalentTo(TheDefaultsOfThePortfolios),
                    $"WHAT: the Portfolio level's defaults came as {portfolios.ToJsonString()}. WHY: the level right above the Teams also holds the dependency, size estimate and feature owner fields. HOW: write all five members.");
                Assert.That(portfolios["defaults"]?["dependencyField"], Is.Null, $"WHAT: an unset dependency field came as {portfolios["defaults"]?["dependencyField"]?.ToJsonString()}. WHY: a held setting that is not set reads as null. HOW: write null.");
                Assert.That(teams["defaultsVersion"]?.GetValue<string>(), Is.Not.Null.And.Not.Empty, $"WHAT: the Team level came as {teams.ToJsonString()}. WHY: a defaults save sends the version back. HOW: answer defaultsVersion as a string.");
            }
        }

        [Test]
        public async Task A_System_Admin_saves_a_levels_defaults_and_is_answered_no_content()
        {
            var version = LevelOf(await TheMappingOf(jira), 1)["defaultsVersion"]?.GetValue<string>();

            using var response = await Client.AsSystemAdmin().PutAsJsonAsync($"/api/latest/connection-mappings/{jira}/levels/1/defaults",
                new { parentSources = new[] { new { kind = "TrackerParent" } }, version, startUpdates = false });
            var after = LevelOf(await TheMappingOf(jira), 1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent),
                    $"WHAT: PUT defaults answered {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}. WHY: the tab closes the edit on success. HOW: read parentSources, version and startUpdates from the body and answer 204.");
                Assert.That(after["defaults"]?["parentSources"]?.AsArray().Select(entry => entry!["kind"]!.GetValue<string>()), Is.EqualTo(TrackerParentOnly),
                    $"WHAT: after the save the Team level reads {after.ToJsonString()}. WHY: the saved list is what its Teams follow. HOW: store the sent list.");
            }
        }

        [Test]
        public async Task A_System_Admin_saves_the_first_defaults_of_a_level_that_holds_none_without_a_version()
        {
            var connection = await AJiraConnectionWithNothingStored();

            using var response = await Client.AsSystemAdmin().PutAsJsonAsync($"/api/latest/connection-mappings/{connection}/levels/1/defaults",
                new { parentSources = new[] { new { kind = "TrackerParent" } }, startUpdates = false });
            var after = LevelOf(await TheMappingOf(connection), 1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent),
                    $"WHAT: a first PUT defaults without a version answered {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}. WHY: a level that holds no defaults yet has no version to send back, as a level added later or a connection made later. HOW: accept a missing version while the level holds no stored defaults.");
                Assert.That(after["defaultsVersion"]?.GetValue<string>(), Is.Not.Null.And.Not.Empty,
                    $"WHAT: after the first save the level reads {after.ToJsonString()}. WHY: the next save must send the version of what is now stored. HOW: answer the stored defaults' version.");
            }
        }

        [Test]
        public async Task A_setting_the_level_does_not_hold_is_answered_400_level_default_not_offered()
        {
            var version = LevelOf(await TheMappingOf(jira), 1)["defaultsVersion"]?.GetValue<string>();

            using var response = await Client.AsSystemAdmin().PutAsJsonAsync($"/api/latest/connection-mappings/{jira}/levels/1/defaults",
                new { dependencyField = 1, version, startUpdates = false });

            await ThenTheRefusalIs(response, HttpStatusCode.BadRequest, "level-default-not-offered");
        }

        [Test]
        public async Task A_defaults_save_on_an_outdated_version_is_answered_409_mapping_changed_meanwhile()
        {
            using var response = await Client.AsSystemAdmin().PutAsJsonAsync($"/api/latest/connection-mappings/{jira}/levels/1/defaults",
                new { parentSources = new[] { new { kind = "TrackerParent" } }, version = Guid.NewGuid().ToString(), startUpdates = false });

            await ThenTheRefusalIs(response, HttpStatusCode.Conflict, "mapping-changed-meanwhile");
        }

        [Test]
        public async Task A_defaults_save_for_a_level_that_is_not_held_is_answered_404_level_not_found()
        {
            using var response = await Client.AsSystemAdmin().PutAsJsonAsync($"/api/latest/connection-mappings/{jira}/levels/9/defaults",
                new { version = Guid.NewGuid().ToString(), startUpdates = false });

            await ThenTheRefusalIs(response, HttpStatusCode.NotFound, "level-not-found");
        }

        [Test]
        public async Task A_defaults_save_for_a_connection_that_does_not_exist_is_answered_404_connection_not_found()
        {
            using var response = await Client.AsSystemAdmin().PutAsJsonAsync("/api/latest/connection-mappings/987654/levels/1/defaults",
                new { version = Guid.NewGuid().ToString(), startUpdates = false });

            await ThenTheRefusalIs(response, HttpStatusCode.NotFound, "connection-not-found");
        }

        [Test]
        public async Task A_signed_in_user_who_is_no_admin_cannot_save_a_levels_defaults()
        {
            using var response = await Client.AsViewer().PutAsJsonAsync($"/api/latest/connection-mappings/{jira}/levels/1/defaults",
                new { parentSources = new[] { new { kind = "TrackerParent" } }, version = Guid.NewGuid().ToString(), startUpdates = false });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden),
                $"WHAT: a viewer's PUT defaults answered {(int)response.StatusCode}. WHY: only a System Admin sets a level's defaults. HOW: guard the write for System Admins.");
        }

        private static JsonObject LevelOf(JsonObject mapping, int level)
            => mapping["levels"]!.AsArray().First(each => each!["level"]!.GetValue<int>() == level)!.AsObject();

        [Test]
        public async Task A_signed_in_user_who_is_no_admin_cannot_change_a_mapping()
        {
            var version = await TheVersionOf(jira);

            using var response = await Client.AsViewer().PostAsJsonAsync($"/api/latest/connection-mappings/{jira}/levels/1/types", new { type = "Task", version });
            var after = await TheMappingOf(jira);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden),
                    $"WHAT: a viewer's POST types answered {(int)response.StatusCode}. WHY: only a System Admin maps item types. HOW: guard the write for System Admins.");
                Assert.That(TypesOnTheTeamLevel(after), Is.EqualTo(StoryBugSpike), "WHAT: a viewer's add changed the mapping. WHY: a refused write writes nothing. HOW: refuse before writing.");
            }
        }

        private static async Task ThenTheRefusalIs(HttpResponseMessage response, HttpStatusCode status, string code)
        {
            var body = await response.Content.ReadAsStringAsync();
            var problem = string.IsNullOrWhiteSpace(body) || !body.TrimStart().StartsWith('{') ? null : JsonNode.Parse(body);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(status), $"WHAT: the write answered {(int)response.StatusCode} {body}. WHY: a caller tells this refusal from success and other refusals. HOW: answer {(int)status}.");
                Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo(code), $"WHAT: the refusal carries code {problem?["code"]?.ToJsonString() ?? "none"}. WHY: the dialog and the clients tell refusals apart by code. HOW: set code {code}.");
                Assert.That(problem?["detail"]?.GetValue<string>(), Is.Not.Null.And.Not.Empty, $"WHAT: the refusal reads {body}. WHY: the person learns what went wrong and what to do. HOW: say what, why and how in detail.");
            }
        }

        private async Task<int> AJiraConnectionWithNothingStored()
        {
            using var scope = NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = AConnection(WorkTrackingSystems.Jira, "new.atlassian.net");
            dbContext.WorkTrackingSystemConnections.Add(connection);
            await dbContext.SaveChangesAsync();
            return connection.Id;
        }

        private async Task<int> AServiceNowConnectionIsAdded()
        {
            using var scope = NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = AConnection(WorkTrackingSystems.ServiceNow, "letpeoplework.service-now.com");
            dbContext.WorkTrackingSystemConnections.Add(connection);
            await dbContext.SaveChangesAsync();
            return connection.Id;
        }

        private async Task<string> TheVersionOf(int connection) => (await TheMappingOf(connection))["version"]!.GetValue<string>();

        private async Task<JsonObject> TheMappingOf(int connection)
        {
            using var response = await Client.AsViewer().GetAsync($"/api/latest/connection-mappings/{connection}");
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"WHAT: GET connection-mappings/{connection} answered {(int)response.StatusCode} {body}. WHY: the tab reads the mapping before every write. HOW: answer the mapping of a stored connection.");
            return JsonNode.Parse(body)!.AsObject();
        }

        private static string[] TypesOnTheTeamLevel(JsonObject mapping)
            => [.. mapping["levels"]!.AsArray().First(level => level!["level"]!.GetValue<int>() == 1)!["types"]!.AsArray().Select(type => type!["name"]!.GetValue<string>())];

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
