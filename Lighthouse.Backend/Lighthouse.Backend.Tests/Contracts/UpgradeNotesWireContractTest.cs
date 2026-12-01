using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What a browser reads and sends for the After the upgrade box: only a System Admin reads the upgrade notes or
    /// dismisses a line; the notes come with the names the box reads; a dismissal of a line that is shown is answered
    /// 204, and one of a type that is not on both levels is refused 400 with the code upgrade-note-not-found.
    /// </summary>
    public class UpgradeNotesWireContractTest : WireContractTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const string NotesRoute = "/api/latest/levels/upgrade-notes";

        private const string DismissalsRoute = "/api/latest/levels/upgrade-notes/dismissals";

        private static readonly string[] TheNamesOfTheNotes = ["needsItemTypes", "typesOnBothLevels"];

        private static readonly string[] TheNamesOfAUnitLine = ["unitKind", "unitId", "unitName", "connectionName"];

        private static readonly string[] TheNamesOfATypeLine = ["connectionId", "connectionName", "type"];

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged);

        [Test]
        public async Task A_user_who_is_no_System_Admin_cannot_read_the_upgrade_notes()
        {
            await GivenJiraListsEpicOnBothLevelsAndRoadmapCrewReadsNoTypes();

            using var response = await Client.AsViewer().GetAsync(NotesRoute);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden),
                $"WHAT: GET {NotesRoute} answered {(int)response.StatusCode} to a signed-in viewer. WHY: the upgrade notes are for System Admins only. HOW: guard the route for System Admins.");
        }

        [Test]
        public async Task A_user_who_is_no_System_Admin_cannot_dismiss_a_type_line()
        {
            var jira = await GivenJiraListsEpicOnBothLevelsAndRoadmapCrewReadsNoTypes();

            using var response = await Client.AsViewer().PostAsJsonAsync(DismissalsRoute, new { connectionId = jira, type = "Epic" });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden),
                $"WHAT: POST {DismissalsRoute} answered {(int)response.StatusCode} to a signed-in viewer. WHY: a dismissal hides the line for every admin, so only a System Admin may make it. HOW: guard the route for System Admins.");
        }

        [Test]
        public async Task A_System_Admin_reads_the_notes_with_the_names_the_box_reads()
        {
            await GivenJiraListsEpicOnBothLevelsAndRoadmapCrewReadsNoTypes();

            using var response = await Client.AsSystemAdmin().GetAsync(NotesRoute);
            var body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"WHAT: GET {NotesRoute} answered {(int)response.StatusCode} {body} to a System Admin. WHY: the box reads the notes from this route. HOW: answer the notes 200.");
            var notes = JsonNode.Parse(body)!.AsObject();
            var unitLines = notes["needsItemTypes"] as JsonArray ?? [];
            var typeLines = notes["typesOnBothLevels"] as JsonArray ?? [];
            using (Assert.EnterMultipleScope())
            {
                Assert.That(notes.Select(member => member.Key), Is.SupersetOf(TheNamesOfTheNotes),
                    $"WHAT: the notes came as {body}. WHY: the browser reads the two kinds of line by these names. HOW: serialise the notes view in camelCase.");
                Assert.That(unitLines.Select(line => line!.AsObject().Select(member => member.Key)).ToList(), Has.Count.EqualTo(1).And.All.SupersetOf(TheNamesOfAUnitLine),
                    $"WHAT: the unit lines came as {unitLines.ToJsonString()}. WHY: the box names the unit and its connection and links to its settings by kind and number. HOW: answer one line for Roadmap Crew with these names.");
                Assert.That(typeLines.Select(line => line!.AsObject().Select(member => member.Key)).ToList(), Has.Count.EqualTo(1).And.All.SupersetOf(TheNamesOfATypeLine),
                    $"WHAT: the type lines came as {typeLines.ToJsonString()}. WHY: the box names the type and connection and dismisses by connection id and type. HOW: answer one line for Epic with these names.");
                Assert.That(unitLines.Select(line => $"{line!["unitKind"]} {line["unitName"]} on {line["connectionName"]}"), Is.EqualTo(new[] { $"Team Roadmap Crew on {Jira}" }),
                    $"WHAT: the unit lines came as {unitLines.ToJsonString()}. WHY: the browser links a Team line to the Team's settings by the stored level key. HOW: answer unitKind as Team or Portfolio.");
            }
        }

        [Test]
        public async Task A_System_Admin_dismissing_a_type_line_that_is_shown_is_answered_no_content()
        {
            var jira = await GivenJiraListsEpicOnBothLevelsAndRoadmapCrewReadsNoTypes();

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync(DismissalsRoute, new { connectionId = jira, type = "epic" });
            var body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent),
                $"WHAT: dismissing epic on {Jira} answered {(int)response.StatusCode} {body}. WHY: Epic is on both levels there, whatever the case it is named in, and the box hides the line on success. HOW: answer a done dismissal 204.");
        }

        [Test]
        public async Task A_System_Admin_dismissing_a_type_that_is_not_on_both_levels_is_refused_with_upgrade_note_not_found()
        {
            var jira = await GivenJiraListsEpicOnBothLevelsAndRoadmapCrewReadsNoTypes();

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync(DismissalsRoute, new { connectionId = jira, type = "Story" });
            var body = await response.Content.ReadAsStringAsync();
            var problem = string.IsNullOrWhiteSpace(body) || !body.TrimStart().StartsWith('{') ? null : JsonNode.Parse(body);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                    $"WHAT: dismissing Story on {Jira}, listed only for Teams, answered {(int)response.StatusCode} {body}. WHY: there is no such line to dismiss. HOW: answer a not-found dismissal 400.");
                Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo("upgrade-note-not-found"),
                    $"WHAT: the refusal carries code {problem?["code"]?.ToJsonString() ?? "none"}. WHY: a caller tells this refusal from others by its code. HOW: set code upgrade-note-not-found.");
            }
        }

        private async Task<int> GivenJiraListsEpicOnBothLevelsAndRoadmapCrewReadsNoTypes()
        {
            using (var starting = NewScope())
            {
                foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            using var scope = NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var jira = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            jira.Name = Jira;
            dbContext.WorkTrackingSystemConnections.Add(jira);
            dbContext.SaveChanges();

            dbContext.Teams.Add(new Team
            {
                Name = "Roadmap Crew",
                WorkTrackingSystemConnectionId = jira.Id,
                DataRetrievalValue = "project = ROAD",
                WorkItemTypes = [],
                NeedsItemTypes = true,
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            });
            dbContext.SaveChanges();

            await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(ConnectionMapping.From(jira.Id, new Dictionary<LevelId, IReadOnlyList<string>>
            {
                [LevelId.Team] = ["Epic", "Story"],
                [LevelId.Portfolio] = ["Epic"],
            }), CancellationToken.None);

            return jira.Id;
        }
    }
}
