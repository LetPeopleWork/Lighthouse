using System.Net;
using System.Net.Http.Json;
using System.Text;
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

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What a caller sees on the wire when a Team or a Portfolio reads item types its connection lists for its level:
    /// the settings answer its types in the connection's spelling and whether it needs item types, a save naming a
    /// type the connection does not list is answered 400 with a code naming why, and asking to refresh a unit that
    /// needs item types is answered 409.
    /// </summary>
    public class UnmappedItemTypeWireContractTest : WireContractTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private static readonly string[] JustBug = ["Bug"];

        private readonly Dictionary<string, int> unitThatReadsTypes = [];

        private readonly Dictionary<string, int> unitThatNeedsItemTypes = [];

        private int payments;

        private int search;

        private int growth;

        // The free licence allows one Portfolio, and the refusals are pinned on two: one that reads types and one
        // that needs them.
        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => unchanged.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ => PortDoubles.PremiumLicence());
            }));

        [SetUp]
        public async Task AnUpgradedJiraConnectionHoldsThreeTeamsAndTwoPortfolios()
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

                var portfolios = new[] { APortfolio("Checkout", connection.Id, ["Epic"]), APortfolio("Partners", connection.Id, []) };
                dbContext.Portfolios.AddRange(portfolios);
                await dbContext.SaveChangesAsync();

                unitThatReadsTypes["teams"] = payments;
                unitThatReadsTypes["portfolios"] = portfolios[0].Id;
                unitThatNeedsItemTypes["teams"] = growth;
                unitThatNeedsItemTypes["portfolios"] = portfolios[1].Id;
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

        [TestCase("teams", "User Story", "team-item-type-not-on-level", "Team")]
        [TestCase("portfolios", "Epic", "portfolio-item-type-not-on-level", "Portfolio")]
        public async Task Saving_a_unit_with_a_type_its_connection_does_not_list_is_answered_400_naming_the_type_the_level_and_the_connection(string units, string listed, string code, string level)
        {
            var unit = unitThatReadsTypes[units];
            var typesBefore = TypesIn(await SettingsOf(units, unit));
            var settings = await SettingsOf(units, unit);
            settings["workItemTypes"] = new JsonArray(listed, "Spike");

            using var response = await Client.PutAsync($"/api/latest/{units}/{unit}", new StringContent(settings.ToJsonString(), Encoding.UTF8, "application/json"));
            var problem = await ProblemIn(response);
            var after = await SettingsOf(units, unit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), $"WHAT: the save of /{units}/{unit} answered {(int)response.StatusCode}. WHY: a unit may only read types its connection lists for its level. HOW: answer 400.");
                Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo(code), $"WHAT: the refusal carries code {problem?["code"]?.ToJsonString() ?? "none"}. WHY: the form tells this refusal from others by its code. HOW: set code {code}.");
                Assert.That(problem?["detail"]?.GetValue<string>() ?? string.Empty, Does.Contain("Spike").And.Contain(level).And.Contain(Jira), $"WHAT: the refusal reads {problem?["detail"]?.ToJsonString() ?? "nothing"}. WHY: the person saving must learn which type is not on which level of which connection. HOW: name the type, the {level} level and the connection.");
                Assert.That(TypesIn(after), Is.EqualTo(typesBefore), $"WHAT: after the refused save the unit reads [{string.Join(", ", TypesIn(after))}]. WHY: a refused save saves nothing. HOW: refuse before saving.");
            }
        }

        [TestCase("teams", "/api/latest/teams/{0}")]
        [TestCase("portfolios", "/api/latest/portfolios/{0}/refresh")]
        public async Task Asking_to_refresh_a_unit_that_needs_item_types_is_answered_409(string units, string refreshRoute)
        {
            var unit = unitThatNeedsItemTypes[units];

            using var response = await Client.PostAsync(string.Format(System.Globalization.CultureInfo.InvariantCulture, refreshRoute, unit), null);
            var problem = await ProblemIn(response);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict), $"WHAT: the refresh of {units} {unit} answered {(int)response.StatusCode}. WHY: a unit that needs item types is not refreshed until one is ticked. HOW: answer 409.");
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

        private Task<JsonObject> SettingsOf(int teamId) => SettingsOf("teams", teamId);

        private async Task<JsonObject> SettingsOf(string units, int unit)
            => (await Client.GetFromJsonAsync<JsonObject>($"/api/latest/{units}/{unit}/settings"))!;

        private static Portfolio APortfolio(string name, int connectionId, List<string> types) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = $"project = {name.ToUpperInvariant()} AND type = Epic",
            WorkItemTypes = types,
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
        };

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
