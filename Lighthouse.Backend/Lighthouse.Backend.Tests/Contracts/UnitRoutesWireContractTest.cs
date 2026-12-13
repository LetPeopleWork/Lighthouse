using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Platform.Seeding;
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
    public class UnitRoutesWireContractTest : WireContractTest
    {
        public static readonly (string Old, string Unit)[] TheOldAndTheUnitRoutes =
        [
            ("/teams/1", "/levels/1/units/1"),
            ("/teams/1/settings", "/levels/1/units/1/settings"),
            ("/portfolios/1", "/levels/2/units/1"),
            ("/portfolios/1/settings", "/levels/2/units/1/settings"),
            ("/teams/1/feature-list", "/levels/1/units/1/items"),
            ("/portfolios/1/feature-list", "/levels/2/units/1/items"),
            ("/teams", "/levels/1/units"),
            ("/portfolios", "/levels/2/units"),
        ];

        private bool premium = true;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged).WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<IRbacAdministrationService>();
                services.AddScoped<IRbacAdministrationService>(provider => CreateRightsDecorator.Around(ActivatorUtilities.CreateInstance<ClaimsDrivenRbacAdministrationService>(provider)));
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

        [TestCaseSource(nameof(TheOldAndTheUnitRoutes))]
        public async Task A_unit_route_answers_the_status_and_body_of_the_old_route_of_the_same_unit((string Old, string Unit) routes)
        {
            var (oldRoute, unitRoute) = routes;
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
        public async Task A_level_or_a_number_nobody_has_is_a_404_where_the_unit_beside_it_answers(string nobodyHas)
        {
            using var theUnitBesideIt = await Client.AsSystemAdmin().GetAsync("/api/latest/levels/1/units/1");
            using var response = await Client.AsSystemAdmin().GetAsync($"/api/latest{nobodyHas}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(theUnitBesideIt.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: leaf unit 1 at level 1 is not served. WHY: a 404 only means something where the unit routes answer. HOW: serve the unit routes.");
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound),
                    $"WHAT: GET {nobodyHas} answered {(int)response.StatusCode}. WHY: no unit is there. HOW: answer 404 for a level or a number nobody has.");
            }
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
            using var createdAtOld = await Client.AsSystemAdmin().PostAsync(oldRoute, Json(body));
            using var allowed = await Client.AsSystemAdmin().PostAsync(unitRoute, Json(body));
            using var noLevel = await Client.AsSystemAdmin().PostAsync("/api/latest/levels/3/units", Json(body));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusedAtOld.StatusCode, Is.Not.EqualTo(HttpStatusCode.OK), "WHAT: the old create let a viewer create. WHY: this scenario starts from its refusal. HOW: keep the old route as it was.");
                Assert.That(refused.StatusCode, Is.EqualTo(refusedAtOld.StatusCode), $"WHAT: a viewer's create at {unitRoute} answered {(int)refused.StatusCode}, the old create {(int)refusedAtOld.StatusCode}. WHY: the create rights are the old route's. HOW: guard the collection with the create right of its level.");
                Assert.That(allowed.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: a system admin's create at {unitRoute} answered {(int)allowed.StatusCode}. WHY: the old create accepts it. HOW: create the unit on the level in the address.");
                Assert.That(AsCreated(await allowed.Content.ReadAsStringAsync()), Is.EqualTo(AsCreated(await createdAtOld.Content.ReadAsStringAsync())),
                    "WHAT: the unit route answered a created unit that differs from the old create beyond its number. WHY: a client moving to the unit route reads the same body. HOW: answer the settings the old create answers.");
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
        public async Task A_caller_who_may_only_create_upper_units_creates_at_level_2_and_not_at_level_1_as_at_the_old_routes()
        {
            var upperBody = await CreateBodyFrom("/api/latest/portfolios/1/settings");
            var leafBody = await CreateBodyFrom("/api/latest/teams/1/settings");
            using var atOldUpper = await TheCreatorOf("CreatePortfolioOnly").PostAsync("/api/latest/portfolios", Json(upperBody));
            using var atOldLeaf = await TheCreatorOf("CreatePortfolioOnly").PostAsync("/api/latest/teams", Json(leafBody));

            using var atUpper = await TheCreatorOf("CreatePortfolioOnly").PostAsync("/api/latest/levels/2/units", Json(upperBody));
            using var atLeaf = await TheCreatorOf("CreatePortfolioOnly").PostAsync("/api/latest/levels/1/units", Json(leafBody));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(atOldUpper.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: the old upper create refused a caller who may create upper units. WHY: this scenario starts from that right. HOW: keep the old route as it was.");
                Assert.That(atUpper.StatusCode, Is.EqualTo(atOldUpper.StatusCode), $"WHAT: the create at level 2 answered {(int)atUpper.StatusCode}, the old create {(int)atOldUpper.StatusCode}. WHY: the right to create upper units opens level 2. HOW: guard level 2 with the upper create right.");
                Assert.That(atLeaf.StatusCode, Is.EqualTo(atOldLeaf.StatusCode), $"WHAT: the create at level 1 answered {(int)atLeaf.StatusCode}, the old create {(int)atOldLeaf.StatusCode}. WHY: that right does not open level 1. HOW: guard level 1 with the leaf create right.");
                Assert.That(atOldLeaf.StatusCode, Is.Not.EqualTo(HttpStatusCode.OK), "WHAT: the old leaf create accepted a caller who may only create upper units. WHY: this scenario starts from that refusal. HOW: keep the old route as it was.");
            }
        }

        [Test]
        public async Task A_caller_who_may_only_create_leaf_units_creates_at_level_1_and_not_at_level_2_as_at_the_old_routes()
        {
            var upperBody = await CreateBodyFrom("/api/latest/portfolios/1/settings");
            var leafBody = await CreateBodyFrom("/api/latest/teams/1/settings");
            using var atOldLeaf = await TheCreatorOf("CreateTeamOnly").PostAsync("/api/latest/teams", Json(leafBody));
            using var atOldUpper = await TheCreatorOf("CreateTeamOnly").PostAsync("/api/latest/portfolios", Json(upperBody));

            using var atLeaf = await TheCreatorOf("CreateTeamOnly").PostAsync("/api/latest/levels/1/units", Json(leafBody));
            using var atUpper = await TheCreatorOf("CreateTeamOnly").PostAsync("/api/latest/levels/2/units", Json(upperBody));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(atOldLeaf.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: the old leaf create refused a caller who may create leaf units. WHY: this scenario starts from that right. HOW: keep the old route as it was.");
                Assert.That(atLeaf.StatusCode, Is.EqualTo(atOldLeaf.StatusCode), $"WHAT: the create at level 1 answered {(int)atLeaf.StatusCode}, the old create {(int)atOldLeaf.StatusCode}. WHY: the right to create leaf units opens level 1. HOW: guard level 1 with the leaf create right.");
                Assert.That(atUpper.StatusCode, Is.EqualTo(atOldUpper.StatusCode), $"WHAT: the create at level 2 answered {(int)atUpper.StatusCode}, the old create {(int)atOldUpper.StatusCode}. WHY: that right does not open level 2. HOW: guard level 2 with the upper create right.");
                Assert.That(atOldUpper.StatusCode, Is.Not.EqualTo(HttpStatusCode.OK), "WHAT: the old upper create accepted a caller who may only create leaf units. WHY: this scenario starts from that refusal. HOW: keep the old route as it was.");
            }
        }

        [Test]
        public async Task A_save_at_level_2_is_refused_by_the_licence_limit_as_at_the_old_route()
        {
            await GivenMoreUnitsThanTheFreeLimitOnBothLevels();
            var settings = await ReadBody("/api/latest/portfolios/1/settings");
            premium = false;

            using var oldRoute = await Client.AsSystemAdmin().PutAsync("/api/latest/portfolios/1", Json(settings));
            using var unitRoute = await Client.AsSystemAdmin().PutAsync("/api/latest/levels/2/units/1", Json(settings));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(oldRoute.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), "WHAT: the old upper save no longer refuses above the free limit. WHY: this scenario starts from that refusal. HOW: keep the old route as it was.");
                Assert.That(unitRoute.StatusCode, Is.EqualTo(oldRoute.StatusCode), $"WHAT: the save at level 2 answered {(int)unitRoute.StatusCode} above the free limit, the old route {(int)oldRoute.StatusCode}. WHY: the licence rule of level 2 is the old route's. HOW: count the upper units for level 2.");
            }
        }

        [Test]
        public async Task A_refresh_is_refused_at_both_levels_by_the_roles_and_the_licence_limit_as_at_the_old_routes()
        {
            await GivenMoreUnitsThanTheFreeLimitOnBothLevels();

            using var wrongAdminAtOldLeaf = await Client.AsPortfolioAdmin(1).PostAsync("/api/latest/teams/1", null);
            using var wrongAdminAtLeaf = await Client.AsPortfolioAdmin(1).PostAsync("/api/latest/levels/1/units/1/refresh", null);
            using var wrongAdminAtOldUpper = await Client.AsTeamAdmin(1).PostAsync("/api/latest/portfolios/1/refresh", null);
            using var wrongAdminAtUpper = await Client.AsTeamAdmin(1).PostAsync("/api/latest/levels/2/units/1/refresh", null);
            premium = false;
            using var overLimitAtOldLeaf = await Client.AsSystemAdmin().PostAsync("/api/latest/teams/1", null);
            using var overLimitAtLeaf = await Client.AsSystemAdmin().PostAsync("/api/latest/levels/1/units/1/refresh", null);
            using var overLimitAtOldUpper = await Client.AsSystemAdmin().PostAsync("/api/latest/portfolios/1/refresh", null);
            using var overLimitAtUpper = await Client.AsSystemAdmin().PostAsync("/api/latest/levels/2/units/1/refresh", null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(wrongAdminAtOldLeaf.StatusCode, Is.Not.EqualTo(HttpStatusCode.OK), "WHAT: the old leaf refresh let the admin of an upper unit in. WHY: this scenario starts from that refusal. HOW: keep the old route as it was.");
                Assert.That(wrongAdminAtLeaf.StatusCode, Is.EqualTo(wrongAdminAtOldLeaf.StatusCode), "WHAT: the refresh at level 1 answered otherwise to the admin of an upper unit. WHY: the role rule is the old route's. HOW: guard the refresh with the write right of the level in the address.");
                Assert.That(wrongAdminAtOldUpper.StatusCode, Is.Not.EqualTo(HttpStatusCode.OK), "WHAT: the old upper refresh let the admin of a leaf unit in. WHY: this scenario starts from that refusal. HOW: keep the old route as it was.");
                Assert.That(wrongAdminAtUpper.StatusCode, Is.EqualTo(wrongAdminAtOldUpper.StatusCode), "WHAT: the refresh at level 2 answered otherwise to the admin of a leaf unit. WHY: the role rule is the old route's. HOW: guard the refresh with the write right of the level in the address.");
                Assert.That(overLimitAtOldLeaf.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), "WHAT: the old leaf refresh no longer refuses above the free limit. WHY: this scenario starts from that refusal. HOW: keep the old route as it was.");
                Assert.That(overLimitAtLeaf.StatusCode, Is.EqualTo(overLimitAtOldLeaf.StatusCode), "WHAT: the refresh at level 1 answered otherwise above the free limit. WHY: the licence rule is the old route's. HOW: count the leaf units for level 1.");
                Assert.That(overLimitAtOldUpper.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), "WHAT: the old upper refresh no longer refuses above the free limit. WHY: this scenario starts from that refusal. HOW: keep the old route as it was.");
                Assert.That(overLimitAtUpper.StatusCode, Is.EqualTo(overLimitAtOldUpper.StatusCode), "WHAT: the refresh at level 2 answered otherwise above the free limit. WHY: the licence rule is the old route's. HOW: count the upper units for level 2.");
            }
        }

        [TestCase("/api/latest/teams/1", "/api/latest/levels/1/units/1", "PUT")]
        [TestCase("/api/latest/portfolios/1", "/api/latest/levels/2/units/1", "PUT")]
        [TestCase("/api/latest/teams", "/api/latest/levels/1/units", "POST")]
        [TestCase("/api/latest/portfolios", "/api/latest/levels/2/units", "POST")]
        public async Task A_body_that_is_no_JSON_is_refused_at_the_unit_route_as_at_the_old_route(string oldRoute, string unitRoute, string verb)
        {
            using var atOld = await Client.AsSystemAdmin().SendAsync(new HttpRequestMessage(new HttpMethod(verb), oldRoute) { Content = Json("{\"name\":") });
            using var atUnit = await Client.AsSystemAdmin().SendAsync(new HttpRequestMessage(new HttpMethod(verb), unitRoute) { Content = Json("{\"name\":") });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(atOld.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "WHAT: the old route no longer refuses a body that is no JSON. WHY: this scenario starts from that refusal. HOW: keep the old route as it was.");
                Assert.That(atUnit.StatusCode, Is.EqualTo(atOld.StatusCode), $"WHAT: {verb} {unitRoute} answered {(int)atUnit.StatusCode} to a body that is no JSON, the old route {(int)atOld.StatusCode}. WHY: a client moving to the unit route gets the same refusal. HOW: bind the body as the old route does.");
                Assert.That(WithoutTheRequestId(await atUnit.Content.ReadAsStringAsync()), Is.EqualTo(WithoutTheRequestId(await atOld.Content.ReadAsStringAsync())),
                    "WHAT: the refusal body of the unit route differs from the old route's beyond its request id. WHY: the body is what the client reads. HOW: refuse with the same problem details.");
            }
        }

        private HttpClient TheCreatorOf(string right)
        {
            var client = Client.AsViewer("creator");
            client.DefaultRequestHeaders.Remove(TestAuthHandler.RolesHeader);
            client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, right);
            return client;
        }

        private async Task<string> CreateBodyFrom(string settingsRoute)
        {
            var settings = JsonNode.Parse(await ReadBody(settingsRoute))!.AsObject();
            settings["id"] = 0;
            settings["name"] = "Ocean";
            return settings.ToJsonString();
        }

        private async Task GivenMoreUnitsThanTheFreeLimitOnBothLevels()
        {
            using var scope = NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = context.Teams.Single().WorkTrackingSystemConnectionId;
            foreach (var number in Enumerable.Range(2, 5))
            {
                context.Teams.Add(new Team { Id = number, Name = $"Crew {number}", WorkTrackingSystemConnectionId = connection, DataRetrievalValue = "project = PAY" });
                context.Portfolios.Add(new Portfolio { Id = number, Name = $"Programme {number}", WorkTrackingSystemConnectionId = connection, DataRetrievalValue = "project = PAY" });
            }

            await context.SaveChangesAsync();
        }

        private static string WithoutTheRequestId(string body)
        {
            if (string.IsNullOrWhiteSpace(body) || JsonNode.Parse(body) is not JsonObject problem)
            {
                return body;
            }

            problem.Remove("traceId");
            return problem.ToJsonString();
        }

        /// <summary>The test identity service, except that a caller carrying the grant CreatePortfolioOnly or CreateTeamOnly holds exactly that create right.</summary>
        public class CreateRightsDecorator : DispatchProxy
        {
            private IRbacAdministrationService inner = null!;

            public static IRbacAdministrationService Around(IRbacAdministrationService service)
            {
                var proxy = Create<IRbacAdministrationService, CreateRightsDecorator>();
                ((CreateRightsDecorator)(object)proxy).inner = service;
                return proxy;
            }

            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                if (targetMethod?.Name == nameof(IRbacAdministrationService.CanSatisfyRequirementAsync)
                    && args![1] is RbacGuardRequirement requirement
                    && args[0] is System.Security.Claims.ClaimsPrincipal user
                    && ((requirement == RbacGuardRequirement.CanCreatePortfolio && user.HasClaim("rbac_grant", "CreatePortfolioOnly"))
                        || (requirement == RbacGuardRequirement.CanCreateTeam && user.HasClaim("rbac_grant", "CreateTeamOnly"))))
                {
                    return Task.FromResult(true);
                }

                return targetMethod!.Invoke(inner, args);
            }
        }

        private static string AsCreated(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return body;
            }

            var created = JsonNode.Parse(body)!.AsObject();
            foreach (var number in new[] { "id", "concurrencyToken", "lastUpdated" })
            {
                created.Remove(number);
            }

            return created.ToJsonString();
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
