using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.API.Swagger;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What an API client sees of the unit routes: /levels/{level}/units/{unit} and its refresh and settings answer the
    /// same status and JSON body as /teams/{unit} for level 1 and /portfolios/{unit} for level 2; the roles and the
    /// licence limit that guard an old route guard the unit route of the same level; a level nobody has is a 404; and
    /// the published API description lists the unit routes and marks the old unit routes deprecated.
    /// </summary>
    public partial class UnitRoutesWireContractTest : WireContractTest
    {
        private static readonly string[] TheThreeUnitPaths = ["unit", "refresh", "settings"];

        [GeneratedRegex(@"^/api/v1/levels/\{[^}]+\}/units/\{[^}]+\}(/refresh|/settings)?$")]
        private static partial Regex UnitPath();

        [GeneratedRegex(@"^/api/v1/(teams|portfolios)(/\{[^}]+\})?(/refresh|/settings|/forecast-filter/schema)?$")]
        private static partial Regex OldUnitPath();

        private bool premium = true;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged).WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ =>
                {
                    var licence = new Mock<ILicenseService>();
                    licence.Setup(service => service.CanUsePremiumFeatures()).Returns(premium);
                    return licence.Object;
                });
            }));

        [SetUp]
        public async Task TheLevelsAreBuiltAndTwoLevelsHoldUnitsOfTheSameNumber()
        {
            premium = true;
            using var scope = NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();
            context.Teams.Add(new Team { Id = 1, Name = "Payments crew", WorkTrackingSystemConnectionId = connection.Id, DataRetrievalValue = "project = PAY" });
            context.Portfolios.Add(new Portfolio { Id = 1, Name = "Roadmap", WorkTrackingSystemConnectionId = connection.Id, DataRetrievalValue = "project = PAY" });
            await context.SaveChangesAsync();
        }

        [TestCase("/teams/1", "/levels/1/units/1")]
        [TestCase("/teams/1/settings", "/levels/1/units/1/settings")]
        [TestCase("/portfolios/1", "/levels/2/units/1")]
        [TestCase("/portfolios/1/settings", "/levels/2/units/1/settings")]
        [TestCase("/teams/1/feature-list", "/levels/1/units/1/items")]
        [TestCase("/portfolios/1/feature-list", "/levels/2/units/1/items")]
        [TestCase("/teams", "/levels/1/units")]
        [TestCase("/portfolios", "/levels/2/units")]
        public async Task A_unit_route_answers_the_status_and_body_of_the_old_route_of_the_same_unit(string oldRoute, string unitRoute)
        {
            using var before = await Client.AsSystemAdmin().GetAsync($"/api/latest{oldRoute}");
            using var response = await Client.AsSystemAdmin().GetAsync($"/api/latest{unitRoute}");

            await Then.TheAnswerIs(response, before, unitRoute, oldRoute);
        }

        [TestCase("/levels/3/units/1")]
        [TestCase("/levels/3/units/1/settings")]
        [TestCase("/levels/1/units/99")]
        [TestCase("/levels/2/units/99/settings")]
        [TestCase("/levels/2/units/99/items")]
        [TestCase("/levels/3/units")]
        public async Task A_level_or_a_number_nobody_has_is_a_404(string unitRoute)
        {
            using var response = await Client.AsSystemAdmin().GetAsync($"/api/latest{unitRoute}");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound),
                $"WHAT: GET {unitRoute} answered {(int)response.StatusCode}. WHY: no unit is there. HOW: answer 404 for a level or a number nobody has.");
        }

        [Test]
        public async Task A_person_who_reads_only_one_level_reads_only_that_levels_unit()
        {
            using var leafOwner = await Client.AsTeamViewer(1).GetAsync("/api/latest/levels/1/units/1");
            using var leafOwnerAtTheUpper = await Client.AsTeamViewer(1).GetAsync("/api/latest/levels/2/units/1");
            using var upperOwner = await Client.AsPortfolioViewer(1).GetAsync("/api/latest/levels/2/units/1");
            using var upperOwnerAtTheLeaf = await Client.AsPortfolioViewer(1).GetAsync("/api/latest/levels/1/units/1");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(leafOwner.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: the viewer of leaf unit 1 could not read it at level 1. WHY: the old route lets them. HOW: apply the leaf unit read rule at level 1.");
                Assert.That(leafOwnerAtTheUpper.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "WHAT: the viewer of leaf unit 1 read upper unit 1 at level 2. WHY: the number is the same but the unit is another, and the old route hides it. HOW: apply the upper unit read rule at level 2.");
                Assert.That(upperOwner.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: the viewer of upper unit 1 could not read it at level 2. WHY: the old route lets them. HOW: apply the upper unit read rule at level 2.");
                Assert.That(upperOwnerAtTheLeaf.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "WHAT: the viewer of upper unit 1 read leaf unit 1 at level 1. WHY: the number is the same but the unit is another, and the old route hides it. HOW: apply the leaf unit read rule at level 1.");
            }
        }

        [Test]
        public async Task A_person_who_administers_only_one_level_changes_only_that_levels_unit_and_deletes_none()
        {
            var leafSettings = await ReadBody("/api/latest/levels/1/units/1/settings");
            var upperSettings = await ReadBody("/api/latest/levels/2/units/1/settings");

            using var leafAtLeaf = await Client.AsTeamAdmin(1).PutAsync("/api/latest/levels/1/units/1", Json(leafSettings));
            using var upperAtLeaf = await Client.AsPortfolioAdmin(1).PutAsync("/api/latest/levels/1/units/1", Json(leafSettings));
            using var upperAtUpper = await Client.AsPortfolioAdmin(1).PutAsync("/api/latest/levels/2/units/1", Json(upperSettings));
            using var leafAtUpper = await Client.AsTeamAdmin(1).PutAsync("/api/latest/levels/2/units/1", Json(upperSettings));
            using var deleteAtLeaf = await Client.AsTeamAdmin(1).DeleteAsync("/api/latest/levels/1/units/1");
            using var deleteAtUpper = await Client.AsPortfolioAdmin(1).DeleteAsync("/api/latest/levels/2/units/1");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(leafAtLeaf.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: the admin of leaf unit 1 could not save it at level 1. WHY: the old route lets them. HOW: apply the leaf unit write rule at level 1.");
                Assert.That(upperAtLeaf.StatusCode, Is.Not.EqualTo(HttpStatusCode.OK), "WHAT: the admin of upper unit 1 saved leaf unit 1 at level 1. WHY: they hold no right on that leaf unit. HOW: apply the leaf unit write rule at level 1.");
                Assert.That(upperAtUpper.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: the admin of upper unit 1 could not save it at level 2. WHY: the old route lets them. HOW: apply the upper unit write rule at level 2.");
                Assert.That(leafAtUpper.StatusCode, Is.Not.EqualTo(HttpStatusCode.OK), "WHAT: the admin of leaf unit 1 saved upper unit 1 at level 2. WHY: they hold no right on that upper unit. HOW: apply the upper unit write rule at level 2.");
                Assert.That(deleteAtLeaf.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), "WHAT: a unit admin deleted a leaf unit. WHY: only a system admin may delete a unit. HOW: guard the delete as the old route does.");
                Assert.That(deleteAtUpper.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), "WHAT: a unit admin deleted an upper unit. WHY: only a system admin may delete a unit. HOW: guard the delete as the old route does.");
            }
        }

        [TestCase("/api/latest/teams", "/api/latest/levels/1/units", "/api/latest/teams/1/settings")]
        [TestCase("/api/latest/portfolios", "/api/latest/levels/2/units", "/api/latest/portfolios/1/settings")]
        public async Task A_create_at_the_unit_collection_is_guarded_and_answered_as_the_old_create(string oldRoute, string unitRoute, string settingsRoute)
        {
            var settings = JsonNode.Parse(await ReadBody(settingsRoute))!.AsObject();
            settings["id"] = 0;
            settings["name"] = "Ocean";
            var body = settings.ToJsonString();

            using var refusedAtOld = await Client.AsPortfolioViewer(1).PostAsync(oldRoute, Json(body));
            using var refused = await Client.AsPortfolioViewer(1).PostAsync(unitRoute, Json(body));
            using var allowed = await Client.AsSystemAdmin().PostAsync(unitRoute, Json(body));
            using var noLevel = await Client.AsSystemAdmin().PostAsync("/api/latest/levels/3/units", Json(body));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusedAtOld.StatusCode, Is.Not.EqualTo(HttpStatusCode.OK), "WHAT: the old create let a viewer create. WHY: this scenario starts from its refusal. HOW: keep the old route as it was.");
                Assert.That(refused.StatusCode, Is.EqualTo(refusedAtOld.StatusCode), $"WHAT: a viewer's create at {unitRoute} answered {(int)refused.StatusCode}, the old create {(int)refusedAtOld.StatusCode}. WHY: the create rights are the old route's. HOW: guard the collection with the create right of its level.");
                Assert.That(allowed.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: a system admin's create at {unitRoute} answered {(int)allowed.StatusCode}. WHY: the old create accepts it. HOW: create the unit on the level in the address.");
                Assert.That(noLevel.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "WHAT: a create at level 3 did not answer 404. WHY: no level 3 exists. HOW: answer 404 for a level nobody has.");
            }
        }

        [Test]
        public async Task A_save_is_refused_by_the_licence_limit_at_the_unit_route_as_at_the_old_route()
        {
            using (var scope = NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var connection = context.Teams.Single().WorkTrackingSystemConnectionId;
                foreach (var number in Enumerable.Range(2, 5))
                {
                    context.Teams.Add(new Team { Id = number, Name = $"Crew {number}", WorkTrackingSystemConnectionId = connection, DataRetrievalValue = "project = PAY" });
                }

                await context.SaveChangesAsync();
            }

            var settings = await ReadBody("/api/latest/teams/1/settings");
            premium = false;

            using var oldRoute = await Client.AsSystemAdmin().PutAsync("/api/latest/teams/1", Json(settings));
            using var unitRoute = await Client.AsSystemAdmin().PutAsync("/api/latest/levels/1/units/1", Json(settings));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(oldRoute.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), "WHAT: the old route no longer refuses a save above the free limit. WHY: this scenario starts from that refusal. HOW: keep the old route as it was.");
                Assert.That(unitRoute.StatusCode, Is.EqualTo(oldRoute.StatusCode), $"WHAT: the unit route answered {(int)unitRoute.StatusCode} above the free limit, the old route {(int)oldRoute.StatusCode}. WHY: the licence rule is the old route's. HOW: guard the unit route with the same licence check.");
            }
        }

        [Test]
        public void The_API_description_lists_the_unit_routes_and_marks_the_old_unit_routes_deprecated()
        {
            var paths = JsonNode.Parse(File.ReadAllText(OpenApiDocumentWriter.CommittedDocumentPath()))!["paths"]!.AsObject();
            var unitPaths = paths.Where(path => UnitPath().IsMatch(path.Key)).ToList();
            var oldPaths = paths.Where(path => OldUnitPath().IsMatch(path.Key)).ToList();
            var notDeprecated = oldPaths.SelectMany(path => path.Value!.AsObject().Select(operation => $"{operation.Key.ToUpperInvariant()} {path.Key}"))
                .Where(operation => !IsDeprecated(paths, operation)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unitPaths.Select(path => path.Key.EndsWith("/refresh") ? "refresh" : path.Key.EndsWith("/settings") ? "settings" : "unit").Distinct(), Is.EquivalentTo(TheThreeUnitPaths),
                    $"WHAT: the unit paths are {string.Join(", ", unitPaths.Select(path => path.Key))}. WHY: a client reads and changes a unit at the unit, its refresh and its settings. HOW: publish /levels/{{level}}/units/{{unit}} with /refresh and /settings.");
                Assert.That(oldPaths, Is.Not.Empty, "WHAT: the document holds no old route of the units. WHY: they still answer. HOW: keep them in the description.");
                Assert.That(notDeprecated, Is.Empty,
                    "WHAT: these old routes are not marked deprecated. WHY: a client moving to the unit routes learns it from the description. HOW: mark each operation of the old unit controllers deprecated.");
            }
        }

        private static bool IsDeprecated(JsonObject paths, string operation)
        {
            var parts = operation.Split(' ');
            return paths[parts[1]]![parts[0].ToLowerInvariant()]?["deprecated"]?.GetValue<bool>() == true;
        }

        private async Task<string> ReadBody(string route)
        {
            using var response = await Client.AsSystemAdmin().GetAsync(route);
            return await response.Content.ReadAsStringAsync();
        }

        private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

        private static class Then
        {
            private static JsonNode? Parsed(string text)
            {
                try
                {
                    return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
                }
                catch (System.Text.Json.JsonException)
                {
                    return JsonValue.Create(text);
                }
            }

            public static async Task TheAnswerIs(HttpResponseMessage actual, HttpResponseMessage expected, string unitRoute, string oldRoute)
            {
                var body = await actual.Content.ReadAsStringAsync();
                var expectedBody = await expected.Content.ReadAsStringAsync();
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(actual.StatusCode, Is.EqualTo(expected.StatusCode),
                        $"WHAT: {unitRoute} answered {(int)actual.StatusCode}, {oldRoute} answers {(int)expected.StatusCode}. WHY: a client moving to the unit route must get what the old route gave. HOW: serve the unit of the level in the address.");
                    Assert.That(JsonNode.DeepEquals(Parsed(body), Parsed(expectedBody)), Is.True,
                        $"WHAT: {unitRoute} answered {body}, {oldRoute} answers {expectedBody}. WHY: the body is what the client reads. HOW: answer the old route's body, field for field.");
                }
            }
        }
    }
}
