using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What a client, released apart from the backend, sees on the wire when a System Admin removes the level above the
    /// Teams and adds it back, on any licence: DELETE levels/2 answers 204, or 409 level-holds-units naming how
    /// many units are left, 404 level-not-found once it is gone; DELETE levels/1 answers 400
    /// leaf-level-cannot-be-removed; POST levels answers 201 with the level in its seeded words, or 409 level-exists;
    /// a Portfolio create while the level is gone answers 409 level-removed; the levels read counts the units of each
    /// level as unitCount. Nobody but a System Admin removes or adds a level.
    /// </summary>
    public class LevelRemovedWireContractTest : WireContractTest
    {
        private const string LevelsRoute = "/api/latest/levels";

        private const string LevelTwoRoute = "/api/latest/levels/2";

        private const string ChangedMeanwhileDetail = "Someone changed the levels meanwhile. Load them again and retry.";

        private static readonly string[] BothLevels = ["1", "2"];

        private static readonly string[] TeamsOnly = ["1"];

        private static readonly int?[] NoUnits = [0];





        private readonly SomeoneElseWritesInBetween someoneElse = new();

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged).WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ =>
                {
                    var licence = new Mock<ILicenseService>();
                    licence.Setup(service => service.CanUsePremiumFeatures()).Returns(false);
                    return licence.Object;
                });
                services.RemoveAll<IOrganisationStructureStore>();
                services.AddScoped<IOrganisationStructureStore>(provider => new StoreWhereSomeoneElseWritesInBetween(
                    new OrganisationStructureStore(provider.GetRequiredService<LighthouseAppContext>()),
                    provider.GetRequiredService<IServiceScopeFactory>(),
                    someoneElse));
            }));

        [SetUp]
        public async Task TheLevelsAreBuiltOnTheFreeTier()
        {
            someoneElse.Forget();
            using var scope = NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        [Test]
        public async Task Removing_level_two_while_it_holds_Portfolios_is_refused_with_level_holds_units_naming_how_many()
        {
            PortfoliosAreStored(2);

            using var response = await Client.AsSystemAdmin().DeleteAsync(LevelTwoRoute);
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict),
                $"WHAT: DELETE {LevelTwoRoute} with 2 Portfolios answered {(int)response.StatusCode} {body}. WHY: a level that holds units cannot go. HOW: answer 409.");
            Assert.That(CodeOf(body), Is.EqualTo("level-holds-units"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: a client tells this refusal from others by its code. HOW: set code level-holds-units.");
            Assert.That(DetailOf(body), Is.EqualTo("Delete the 2 Portfolios first to remove this level."),
                $"WHAT: the refusal reads {body}. WHY: the caller must learn how many units to delete first, in the organisation's word. HOW: name the count and the level's unit plural in detail.");
            Assert.That(await LevelKeys(), Is.EqualTo(BothLevels),
                "WHAT: level 2 is gone after a refused removal. WHY: a refusal saves nothing. HOW: decide before writing.");
        }

        [Test]
        public async Task A_System_Admin_on_the_free_tier_removes_the_empty_level_two_and_the_levels_read_lists_the_Teams_only()
        {
            using var response = await Client.AsSystemAdmin().DeleteAsync(LevelTwoRoute);
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent),
                $"WHAT: DELETE {LevelTwoRoute} with no Portfolio answered {(int)response.StatusCode} {body}. WHY: an empty level 2 is removed on any licence. HOW: answer 204.");
            var levels = await LevelsRead();
            Assert.That(levels.Select(level => level!["level"]?.ToJsonString()), Is.EqualTo(TeamsOnly),
                $"WHAT: GET {LevelsRoute} answered {levels.ToJsonString()}. WHY: a client shows the levels Lighthouse holds. HOW: answer level 1 only.");
            Assert.That(levels.Select(level => level!["unitCount"]?.GetValue<int>()), Is.EqualTo(NoUnits),
                $"WHAT: GET {LevelsRoute} answered {levels.ToJsonString()}. WHY: the browser offers Remove only for a level with no units. HOW: answer each level's unit count as unitCount.");
        }

        [Test]
        public async Task Removing_level_two_once_it_is_gone_is_refused_with_level_not_found()
        {
            await LevelTwoIsRemoved();

            using var response = await Client.AsSystemAdmin().DeleteAsync(LevelTwoRoute);
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound),
                $"WHAT: DELETE {LevelTwoRoute} with level 2 gone answered {(int)response.StatusCode} {body}. WHY: there is no level above the Teams. HOW: answer 404.");
            Assert.That(CodeOf(body), Is.EqualTo("level-not-found"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: a client tells this refusal from others by its code. HOW: set code level-not-found.");
            Assert.That(DetailOf(body), Is.EqualTo("There is no level above Teams to remove."),
                $"WHAT: the refusal reads {body}. WHY: the person reads the detail, in the organisation's words. HOW: say there is no level above the Teams to remove.");
        }

        [Test]
        public async Task Removing_the_Team_level_is_refused_with_leaf_level_cannot_be_removed()
        {
            using var response = await Client.AsSystemAdmin().DeleteAsync("/api/latest/levels/1");
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                $"WHAT: DELETE levels/1 answered {(int)response.StatusCode} {body}. WHY: the level where the work is done always exists. HOW: answer 400.");
            Assert.That(CodeOf(body), Is.EqualTo("leaf-level-cannot-be-removed"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: a client tells this refusal from others by its code. HOW: set code leaf-level-cannot-be-removed.");
            Assert.That(DetailOf(body), Is.EqualTo("The level where the work is done cannot be removed."),
                $"WHAT: the refusal reads {body}. WHY: the person reads the detail. HOW: say the level where the work is done cannot be removed.");
            Assert.That(await LevelKeys(), Is.EqualTo(BothLevels),
                "WHAT: a refused removal of the Team level changed the levels. WHY: a refusal saves nothing. HOW: decide before writing.");
        }

        [Test]
        public async Task Creating_a_Portfolio_while_level_two_is_removed_is_refused_with_level_removed()
        {
            await LevelTwoIsRemoved();
            var connection = AJiraConnectionIsStored();

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync("/api/latest/portfolios", ACheckoutRevamp(connection));
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict),
                $"WHAT: POST portfolios with level 2 removed answered {(int)response.StatusCode} {body}. WHY: no Portfolio may exist without its level. HOW: answer 409.");
            Assert.That(CodeOf(body), Is.EqualTo("level-removed"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: a client tells this refusal from others by its code. HOW: set code level-removed.");
            Assert.That(DetailOf(body), Is.EqualTo("There is no Portfolio level. A System Admin adds it back in Organization, Structure & terms."),
                $"WHAT: the refusal reads {body}. WHY: the caller must learn that the level is gone and where a System Admin adds it back. HOW: say so in detail.");
            Assert.That(PortfoliosStored(), Is.Zero, "WHAT: a refused create stored a Portfolio. WHY: a refusal saves nothing. HOW: check the level before inserting.");
        }

        [Test]
        public async Task A_System_Admin_on_the_free_tier_adds_level_two_back_and_gets_it_in_its_seeded_words()
        {
            await LevelTwoIsRemoved();

            using var response = await Client.AsSystemAdmin().PostAsync(LevelsRoute, null);
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created),
                $"WHAT: POST {LevelsRoute} with level 2 removed answered {(int)response.StatusCode} {body}. WHY: adding the level back is free on every licence. HOW: answer 201.");
            var added = JsonNode.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            Assert.That(
                $"{added?["level"]} {added?["ordinal"]} {added?["unitSingular"]} · {added?["unitPlural"]} / {added?["itemSingular"]} · {added?["itemPlural"]}",
                Is.EqualTo("2 2 Portfolio · Portfolios / Feature · Features"),
                $"WHAT: the added level came as {body}. WHY: a level added back has the seeded words. HOW: answer the new level as the levels read answers it.");
            Assert.That(await LevelKeys(), Is.EqualTo(BothLevels),
                "WHAT: the levels read lists no level 2 after it was added. WHY: the add is saved. HOW: store the level above the Teams.");
        }

        [Test]
        public async Task Adding_level_two_while_it_is_there_is_refused_with_level_exists()
        {
            using var response = await Client.AsSystemAdmin().PostAsync(LevelsRoute, null);
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict),
                $"WHAT: POST {LevelsRoute} with level 2 there answered {(int)response.StatusCode} {body}. WHY: Lighthouse holds two levels at most. HOW: answer 409.");
            Assert.That(CodeOf(body), Is.EqualTo("level-exists"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: a client tells this refusal from others by its code. HOW: set code level-exists.");
            Assert.That(DetailOf(body), Is.EqualTo("The level above Teams exists already."),
                $"WHAT: the refusal reads {body}. WHY: the person reads the detail, in the organisation's words. HOW: say the level above the Teams exists already.");
        }

        [Test]
        public async Task A_System_Admin_on_the_free_tier_adds_a_named_second_level_above_the_Teams_and_gets_it_with_its_words()
        {
            await LevelTwoIsRemoved();

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync(LevelsRoute, ANamedLevelAbove(1, "Program", "Programs", "Change", "Changes"));
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created),
                $"WHAT: POST {LevelsRoute} with a body naming a level above level 1 answered {(int)response.StatusCode} {body}. WHY: a second level is free, and a body "
                + "adds the level it names directly above the level below. HOW: read the optional body and call the add above that level with those words; answer 201.");
            var added = JsonNode.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            Assert.That(
                $"{added?["level"]} {added?["ordinal"]} {added?["unitSingular"]} · {added?["unitPlural"]} / {added?["itemSingular"]} · {added?["itemPlural"]}",
                Is.EqualTo("2 2 Program · Programs / Change · Changes"),
                $"WHAT: the added level came as {body}. WHY: the level is saved with the words it was added with, never seeded ones. HOW: answer the new level as the levels read answers it.");
        }

        [Test]
        public async Task Adding_a_named_third_level_on_the_free_tier_is_refused_with_level_needs_premium_naming_Premium()
        {
            using var response = await Client.AsSystemAdmin().PostAsJsonAsync(LevelsRoute, ANamedLevelAbove(2, "Program", "Programs", "Change", "Changes"));
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden),
                $"WHAT: POST {LevelsRoute} naming a third level on the free tier answered {(int)response.StatusCode} {body}. WHY: more than two levels need Premium. HOW: answer 403.");
            Assert.That(CodeOf(body), Is.EqualTo("level-needs-premium"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: a client tells this refusal from others by its code. HOW: set code level-needs-premium.");
            Assert.That(DetailOf(body), Does.Contain("Premium"),
                $"WHAT: the refusal reads {body}. WHY: the admin must learn that Premium is what is missing. HOW: name Premium in the detail.");
            Assert.That(await LevelKeys(), Is.EqualTo(BothLevels),
                "WHAT: the levels changed after a refused add. WHY: a refusal saves nothing. HOW: decide before writing.");
        }

        [Test]
        public async Task Adding_a_named_level_above_a_level_nobody_created_is_refused_with_level_not_found()
        {
            await LevelTwoIsRemoved();

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync(LevelsRoute, ANamedLevelAbove(7, "Program", "Programs", "Change", "Changes"));
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound),
                $"WHAT: POST {LevelsRoute} naming level 7 as below answered {(int)response.StatusCode} {body}. WHY: a level goes above a level the organization has. HOW: answer 404.");
            Assert.That(CodeOf(body), Is.EqualTo("level-not-found"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: a client tells this refusal from others by its code. HOW: set code level-not-found.");
            Assert.That(await LevelKeys(), Is.EqualTo(TeamsOnly),
                "WHAT: the levels changed after a refused add. WHY: a refusal saves nothing. HOW: decide before writing.");
        }

        [Test]
        public async Task Adding_a_named_level_with_a_blank_name_is_refused_with_level_name_missing()
        {
            await LevelTwoIsRemoved();

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync(LevelsRoute, ANamedLevelAbove(1, "Program", "Programs", "Change", " "));
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                $"WHAT: POST {LevelsRoute} with a blank item plural answered {(int)response.StatusCode} {body}. WHY: a level is named while it is added. HOW: answer 400.");
            Assert.That(CodeOf(body), Is.EqualTo("level-name-missing"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: a client tells this refusal from others by its code. HOW: set code level-name-missing.");
            Assert.That(await LevelKeys(), Is.EqualTo(TeamsOnly),
                "WHAT: the levels changed after a refused add. WHY: a refusal saves nothing. HOW: decide before writing.");
        }

        [Test]
        public async Task A_removal_another_admin_overtook_is_refused_with_level_changed_meanwhile()
        {
            someoneElse.WillRenameLevelOne(times: 1);

            using var response = await Client.AsSystemAdmin().DeleteAsync(LevelTwoRoute);
            var body = await response.Content.ReadAsStringAsync();

            ThenTheRefusalIsChangedMeanwhile($"DELETE {LevelTwoRoute}", response, body);
        }

        [Test]
        public async Task An_add_back_another_admin_overtook_is_refused_with_level_changed_meanwhile()
        {
            await LevelTwoIsRemoved();
            someoneElse.WillRenameLevelOne(times: 1);

            using var response = await Client.AsSystemAdmin().PostAsync(LevelsRoute, null);
            var body = await response.Content.ReadAsStringAsync();

            ThenTheRefusalIsChangedMeanwhile($"POST {LevelsRoute}", response, body);
        }

        [Test]
        public async Task A_Portfolio_create_overtaken_on_every_attempt_is_refused_with_level_changed_meanwhile()
        {
            var connection = AJiraConnectionIsStored();
            someoneElse.WillRenameLevelOne(times: 3);

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync("/api/latest/portfolios", ACheckoutRevamp(connection));
            var body = await response.Content.ReadAsStringAsync();

            ThenTheRefusalIsChangedMeanwhile("POST /api/latest/portfolios", response, body);
            Assert.That(PortfoliosStored(), Is.Zero, "WHAT: a refused create stored a Portfolio. WHY: a refusal saves nothing. HOW: roll the insert back with the lost compare-and-set.");
        }

        [Test]
        public async Task A_user_who_is_no_System_Admin_can_neither_remove_nor_add_a_level()
        {
            using var removal = await Client.AsViewer().DeleteAsync(LevelTwoRoute);
            using var addition = await Client.AsViewer().PostAsync(LevelsRoute, null);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(removal.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden),
                $"WHAT: a viewer's removal answered {(int)removal.StatusCode}. WHY: only a System Admin shapes the structure. HOW: guard DELETE levels/{{level}} for System Admins.");
            Assert.That(addition.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden),
                $"WHAT: a viewer's add answered {(int)addition.StatusCode}. WHY: only a System Admin shapes the structure. HOW: guard POST levels for System Admins.");
            Assert.That(await LevelKeys(), Is.EqualTo(BothLevels),
                "WHAT: a viewer changed the levels. WHY: a refused request saves nothing. HOW: guard the routes before the write.");
        }

        private static void ThenTheRefusalIsChangedMeanwhile(string request, HttpResponseMessage response, string body)
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict),
                $"WHAT: {request}, overtaken by another write, answered {(int)response.StatusCode} {body}. WHY: the write was decided on levels that changed. HOW: answer 409.");
            Assert.That(CodeOf(body), Is.EqualTo("level-changed-meanwhile"),
                $"WHAT: the refusal carries code {CodeOf(body) ?? "none"}. WHY: the browser reloads the levels on this code. HOW: set code level-changed-meanwhile.");
            Assert.That(DetailOf(body), Is.EqualTo(ChangedMeanwhileDetail),
                $"WHAT: the refusal reads {body}. WHY: the person reads the detail. HOW: say '{ChangedMeanwhileDetail}'.");
        }

        private async Task LevelTwoIsRemoved()
        {
            using var response = await Client.AsSystemAdmin().DeleteAsync(LevelTwoRoute);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent), "level 2 must be removed before the scenario's request");
        }

        private async Task<JsonArray> LevelsRead() => JsonNode.Parse(await Client.AsViewer().GetStringAsync(LevelsRoute))!.AsArray();

        private async Task<IReadOnlyList<string?>> LevelKeys() => [.. (await LevelsRead()).Select(level => level!["level"]?.ToJsonString())];

        private static PortfolioSettingDto ACheckoutRevamp(int connection) => new()
        {
            Name = "Checkout Revamp",
            WorkTrackingSystemConnectionId = connection,
            DataRetrievalValue = "project = PAY",
            WorkItemTypes = ["Epic"],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
        };

        private int AJiraConnectionIsStored()
        {
            using var scope = NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            connection.Name = "letpeoplework.atlassian.net";
            dbContext.WorkTrackingSystemConnections.Add(connection);
            dbContext.SaveChanges();
            return connection.Id;
        }

        private void PortfoliosAreStored(int howMany)
        {
            var connection = AJiraConnectionIsStored();
            using var scope = NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.Portfolios.AddRange(Enumerable.Range(1, howMany)
                .Select(number => new Portfolio { Name = $"Portfolio {number}", WorkTrackingSystemConnectionId = connection, DataRetrievalValue = "project = PAY" }));
            dbContext.SaveChanges();
        }

        private int PortfoliosStored()
        {
            using var scope = NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Count();
        }

        private static Dictionary<string, object> ANamedLevelAbove(int below, string unitSingular, string unitPlural, string itemSingular, string itemPlural) => new()
        {
            ["below"] = below,
            ["unitSingular"] = unitSingular,
            ["unitPlural"] = unitPlural,
            ["itemSingular"] = itemSingular,
            ["itemPlural"] = itemPlural,
        };

        private static string? DetailOf(string body)
            => string.IsNullOrWhiteSpace(body) || !body.TrimStart().StartsWith('{') ? null : JsonNode.Parse(body)?["detail"]?.GetValue<string>();

        private static string? CodeOf(string body)
            => string.IsNullOrWhiteSpace(body) || !body.TrimStart().StartsWith('{') ? null : JsonNode.Parse(body)?["code"]?.GetValue<string>();
    }
}
