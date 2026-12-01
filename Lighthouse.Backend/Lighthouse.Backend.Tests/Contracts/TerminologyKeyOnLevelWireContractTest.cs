using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What a client, released apart from the backend, sees on the wire now that the levels own the eight structure
    /// words: Terminology refuses them with 400 terminology-key-on-level and points to the level rename; a level is
    /// renamed with PUT levels/{level}/names, by a System Admin with Premium only, answered 204, 400
    /// level-name-missing, 404 level-not-found or 409 level-changed-meanwhile; and Terminology then reads the new word,
    /// with each entry saying whether it names a level.
    /// </summary>
    public class TerminologyKeyOnLevelWireContractTest : WireContractTest
    {
        private const string TerminologyRoute = "/api/latest/terminology";

        private const string LevelOneNamesRoute = "/api/latest/levels/Team/names";

        private static readonly object Squad = new { unitSingular = "Squad", unitPlural = "Squads", itemSingular = "Task", itemPlural = "Tasks" };

        private readonly TheOtherAdmin otherAdmin = new();

        private bool premium = true;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged).WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ =>
                {
                    var licence = new Mock<ILicenseService>();
                    licence.Setup(service => service.CanUsePremiumFeatures()).Returns(() => premium);
                    return licence.Object;
                });
                services.RemoveAll<IOrganisationStructureStore>();
                services.AddScoped<IOrganisationStructureStore>(provider => new AnotherAdminRenamesInBetween(
                    new OrganisationStructureStore(provider.GetRequiredService<LighthouseAppContext>()),
                    provider.GetRequiredService<IServiceScopeFactory>(),
                    otherAdmin));
            }));

        [SetUp]
        public async Task TheLevelsAreBuiltAndPremiumIsHeld()
        {
            premium = true;
            using var scope = NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        [Test]
        public async Task Changing_a_word_that_names_a_level_through_Terminology_is_refused_pointing_to_the_level_rename()
        {
            using var request = new StringContent((await TerminologyWith(("team", "Squad"), ("cycleTime", "Lead Time"))).ToJsonString(), Encoding.UTF8, "application/json");
            using var response = await Client.AsSystemAdmin().PutAsync(TerminologyRoute, request);
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                $"WHAT: PUT {TerminologyRoute} with team answered {(int)response.StatusCode} {body}. WHY: the levels own the word team now. HOW: refuse the request 400.");
            Assert.That(CodeOf(body), Is.EqualTo("terminology-key-on-level"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: a client tells this refusal from others by its code. HOW: set code terminology-key-on-level.");
            Assert.That(body, Does.Contain("team").And.Contain("PUT api/latest/levels/{level}/names"),
                $"WHAT: the refusal reads {body}. WHY: the caller must learn which word to drop and where a level is renamed. HOW: list team and name the levels route.");
            Assert.That(await WordShownFor("cycleTime"), Is.Not.EqualTo("Lead Time"),
                "WHAT: cycleTime was saved by a refused request. WHY: a refused request saves nothing. HOW: check every key before writing any.");
        }

        [Test]
        public async Task A_System_Admin_with_Premium_renames_a_level_and_Terminology_then_reads_the_new_word()
        {
            using var response = await Client.AsSystemAdmin().PutAsJsonAsync(LevelOneNamesRoute, Squad);
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent),
                $"WHAT: PUT {LevelOneNamesRoute} answered {(int)response.StatusCode} {body}. WHY: a valid rename by a System Admin with Premium is saved. HOW: answer 204.");
            var entries = await TerminologyRead();
            Assert.That(entries["team"]?["value"]?.GetValue<string>(), Is.EqualTo("Squad"),
                $"WHAT: GET terminology/all answers team as {entries["team"]?.ToJsonString()}. WHY: clients read the word from Terminology. HOW: answer it from the level.");
            Assert.That(entries["team"]?["namesALevel"]?.GetValue<bool>(), Is.True,
                $"WHAT: team came as {entries["team"]?.ToJsonString()}. WHY: a client hides and never sends a word that names a level. HOW: mark it namesALevel true.");
            Assert.That(entries["cycleTime"]?["namesALevel"]?.GetValue<bool>(), Is.False,
                $"WHAT: cycleTime came as {entries["cycleTime"]?.ToJsonString()}. WHY: cycleTime stays Terminology's own word. HOW: mark it namesALevel false.");
        }

        [Test]
        public async Task A_rename_with_an_empty_name_is_refused_with_level_name_missing_naming_the_field()
        {
            using var response = await Client.AsSystemAdmin().PutAsJsonAsync(LevelOneNamesRoute, new { unitSingular = "Squad", unitPlural = "Squads", itemSingular = "Task", itemPlural = "" });
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                $"WHAT: a rename with an empty item plural answered {(int)response.StatusCode} {body}. WHY: a level needs all four names. HOW: answer 400.");
            Assert.That(CodeOf(body), Is.EqualTo("level-name-missing"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: a client tells this refusal from others by its code. HOW: set code level-name-missing.");
            Assert.That(body, Does.Contain("itemPlural").IgnoreCase,
                $"WHAT: the refusal reads {body}. WHY: the caller must learn which name is missing. HOW: name the empty field.");
        }

        [Test]
        public async Task A_rename_of_a_level_that_does_not_exist_is_refused_with_level_not_found()
        {
            using var response = await Client.AsSystemAdmin().PutAsJsonAsync("/api/latest/levels/Epic/names", Squad);
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound),
                $"WHAT: renaming level Epic answered {(int)response.StatusCode} {body}. WHY: there is no such level. HOW: answer 404.");
            Assert.That(CodeOf(body), Is.EqualTo("level-not-found"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: a client tells this refusal from others by its code. HOW: set code level-not-found.");
        }

        [Test]
        public async Task A_rename_another_admin_overtook_is_refused_with_level_changed_meanwhile()
        {
            otherAdmin.WillRenameLevelOneOnce();

            using var response = await Client.AsSystemAdmin().PutAsJsonAsync(LevelOneNamesRoute, Squad);
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict),
                $"WHAT: a rename another admin overtook answered {(int)response.StatusCode} {body}. WHY: the admin decided on words no longer there. HOW: answer 409.");
            Assert.That(CodeOf(body), Is.EqualTo("level-changed-meanwhile"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: the browser reloads the levels on this code. HOW: set code level-changed-meanwhile.");
        }

        [Test]
        public async Task A_user_who_is_no_System_Admin_cannot_rename_a_level()
        {
            using var response = await Client.AsViewer().PutAsJsonAsync(LevelOneNamesRoute, Squad);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden),
                $"WHAT: a viewer's rename answered {(int)response.StatusCode}. WHY: only a System Admin names the levels. HOW: guard the route for System Admins.");
        }

        [Test]
        public async Task A_System_Admin_without_Premium_cannot_rename_a_level()
        {
            premium = false;

            using var response = await Client.AsSystemAdmin().PutAsJsonAsync(LevelOneNamesRoute, Squad);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden),
                $"WHAT: a rename without Premium answered {(int)response.StatusCode}. WHY: naming the levels is Premium, as Terminology is. HOW: guard the route with the Premium licence guard.");
        }

        private async Task<JsonArray> TerminologyWith(params (string Key, string Value)[] changes)
        {
            var all = JsonNode.Parse(await Client.AsSystemAdmin().GetStringAsync($"{TerminologyRoute}/all"))!.AsArray();
            var keys = changes.ToDictionary(change => change.Key, change => change.Value);
            var request = new JsonArray();
            foreach (var entry in all.Where(entry => keys.ContainsKey(entry!["key"]!.GetValue<string>())))
            {
                var changed = entry!.DeepClone();
                changed["value"] = keys[entry["key"]!.GetValue<string>()];
                request.Add(changed);
            }

            return request;
        }

        private async Task<Dictionary<string, JsonNode?>> TerminologyRead()
            => JsonNode.Parse(await Client.AsSystemAdmin().GetStringAsync($"{TerminologyRoute}/all"))!.AsArray()
                .ToDictionary(entry => entry!["key"]!.GetValue<string>(), entry => entry);

        private async Task<string?> WordShownFor(string key) => (await TerminologyRead())[key]?["value"]?.GetValue<string>();

        private static string? CodeOf(string body)
            => string.IsNullOrWhiteSpace(body) || !body.TrimStart().StartsWith('{') ? null : JsonNode.Parse(body)?["code"]?.GetValue<string>();
    }
}
