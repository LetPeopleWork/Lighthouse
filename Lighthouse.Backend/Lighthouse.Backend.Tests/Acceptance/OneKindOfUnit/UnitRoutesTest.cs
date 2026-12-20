using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Microsoft.EntityFrameworkCore;
using Lighthouse.Backend.Platform.Host;
using Microsoft.AspNetCore.Mvc.Controllers;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneKindOfUnit
{
    /// <summary>
    /// An API client reads and changes any unit at its level's address, /levels/{level}/units/{unit}, and gets what
    /// the old address of the same unit gives: level 1 answers as /teams/{unit}, level 2 as /portfolios/{unit}, so a
    /// leaf unit and an upper unit that carry the same number are never mixed up. A level nobody has, or a number
    /// nobody has, is a 404. The scenarios send the request to the controller that owns the route, found by its
    /// route, over the real units and ports and with no web host; roles and licence rules are read on the wire in
    /// the wire contract of the same routes.
    /// </summary>
    [TestFixture]
    public class UnitRoutesTest
    {
        private World oldRoutes = null!;

        private World unitRoutes = null!;

        [SetUp]
        public async Task GiveEachRouteFamilyItsOwnIdenticalDatabase()
        {
            oldRoutes = await World.Seeded();
            unitRoutes = await World.Seeded();
        }

        [TearDown]
        public void RemoveTheDatabases()
        {
            oldRoutes.Dispose();
            unitRoutes.Dispose();
        }

        [Test]
        public async Task A_client_reads_a_leaf_unit_and_an_upper_unit_of_the_same_number_at_their_own_level()
        {
            var leafBefore = await oldRoutes.Send("GET", "/teams/1");
            var upperBefore = await oldRoutes.Send("GET", "/portfolios/1");

            var leaf = await unitRoutes.Send("GET", "/levels/1/units/1");
            var upper = await unitRoutes.Send("GET", "/levels/2/units/1");
            var noLevel = await unitRoutes.Send("GET", "/levels/3/units/1");
            var noUnit = await unitRoutes.Send("GET", "/levels/2/units/99");

            using (Assert.EnterMultipleScope())
            {
                Then.Answers(leaf, leafBefore, "level 1 unit 1", "the leaf unit the old address of unit 1 gives");
                Then.Answers(upper, upperBefore, "level 2 unit 1", "the upper unit the old address of unit 1 gives");
                Then.TheBodyNames(leaf, World.LeafUnitName);
                Then.TheBodyNames(upper, World.UpperUnitName);
                Then.IsNotFound(noLevel, "a read at level 3");
                Then.IsNotFound(noUnit, "a read of upper unit 99");
            }
        }

        [Test]
        public async Task A_client_reads_the_settings_of_a_leaf_unit_and_an_upper_unit_at_their_own_level()
        {
            var leafBefore = await oldRoutes.Send("GET", "/teams/1/settings");
            var upperBefore = await oldRoutes.Send("GET", "/portfolios/1/settings");

            var leaf = await unitRoutes.Send("GET", "/levels/1/units/1/settings");
            var upper = await unitRoutes.Send("GET", "/levels/2/units/1/settings");
            var noLevel = await unitRoutes.Send("GET", "/levels/3/units/1/settings");
            var noUnit = await unitRoutes.Send("GET", "/levels/1/units/99/settings");

            using (Assert.EnterMultipleScope())
            {
                Then.Answers(leaf, leafBefore, "level 1 unit 1 settings", "the leaf unit's settings the old address gives");
                Then.Answers(upper, upperBefore, "level 2 unit 1 settings", "the upper unit's settings the old address gives");
                Then.TheBodyNames(leaf, World.LeafUnitName);
                Then.TheBodyNames(upper, World.UpperUnitName);
                Then.IsNotFound(noLevel, "a settings read at level 3");
                Then.IsNotFound(noUnit, "a settings read of leaf unit 99");
            }
        }

        [Test]
        public async Task A_client_renames_the_unit_of_one_level_and_the_unit_of_the_other_level_with_the_same_number_stays()
        {
            var renamedAtOld = await oldRoutes.Send("PUT", "/portfolios/1", await oldRoutes.SettingsRenamedTo("/portfolios/1/settings", "Roadmap 2027"));

            var renamed = await unitRoutes.Send("PUT", "/levels/2/units/1", await unitRoutes.SettingsRenamedTo("/levels/2/units/1/settings", "Roadmap 2027"));
            var upperAfter = await unitRoutes.Send("GET", "/portfolios/1");
            var leafAfter = await unitRoutes.Send("GET", "/teams/1");
            var noLevel = await unitRoutes.Send("PUT", "/levels/3/units/1", await unitRoutes.SettingsRenamedTo("/levels/2/units/1/settings", "Nobody"));
            var noUnit = await unitRoutes.Send("PUT", "/levels/2/units/99", await unitRoutes.SettingsRenamedTo("/levels/2/units/1/settings", "Nobody"));

            using (Assert.EnterMultipleScope())
            {
                Then.Answers(renamed, renamedAtOld, "the rename of upper unit 1 at level 2", "the answer of the old address");
                Then.TheBodyNames(renamed, "Roadmap 2027");
                Then.TheBodyNames(upperAfter, "Roadmap 2027");
                Then.TheBodyNames(leafAfter, World.LeafUnitName);
                Then.IsNotFound(noLevel, "a rename at level 3");
                Then.IsNotFound(noUnit, "a rename of upper unit 99");
            }
        }

        [Test]
        public async Task A_client_renames_a_leaf_unit_at_level_1_and_the_upper_unit_with_the_same_number_stays()
        {
            var renamedAtOld = await oldRoutes.Send("PUT", "/teams/1", await oldRoutes.SettingsRenamedTo("/teams/1/settings", "Billing crew"));

            var renamed = await unitRoutes.Send("PUT", "/levels/1/units/1", await unitRoutes.SettingsRenamedTo("/levels/1/units/1/settings", "Billing crew"));
            var leafAfter = await unitRoutes.Send("GET", "/teams/1");
            var upperAfter = await unitRoutes.Send("GET", "/portfolios/1");

            using (Assert.EnterMultipleScope())
            {
                Then.Answers(renamed, renamedAtOld, "the rename of leaf unit 1 at level 1", "the answer of the old address");
                Then.TheBodyNames(leafAfter, "Billing crew");
                Then.TheBodyNames(upperAfter, World.UpperUnitName);
            }
        }

        [Test]
        public async Task A_client_deletes_the_unit_of_one_level_and_the_unit_of_the_other_level_with_the_same_number_stays()
        {
            var deletedAtOld = await oldRoutes.Send("DELETE", "/portfolios/1");

            var deleted = await unitRoutes.Send("DELETE", "/levels/2/units/1");
            var noLevel = await unitRoutes.Send("DELETE", "/levels/3/units/1");
            var noUnit = await unitRoutes.Send("DELETE", "/levels/2/units/99");

            using (Assert.EnterMultipleScope())
            {
                Then.Answers(deleted, deletedAtOld, "the delete of upper unit 1 at level 2", "the answer of the old address");
                Then.IsNotFound(noLevel, "a delete at level 3");
                Then.IsNotFound(noUnit, "a delete of upper unit 99");
                Then.TheUnitIsStored(unitRoutes, UnitId.ForPortfolio(1), false, "upper unit 1 was deleted at level 2");
                Then.TheUnitIsStored(unitRoutes, UnitId.ForTeam(1), true, "leaf unit 1 carries the number of the deleted upper unit but sits on level 1");
                Then.TheUnitIsStored(unitRoutes, UnitId.ForPortfolio(2), true, "upper unit 2 was not named");
            }
        }

        [Test]
        public async Task A_client_deletes_a_leaf_unit_at_level_1_and_the_upper_unit_with_the_same_number_stays()
        {
            var deletedAtOld = await oldRoutes.Send("DELETE", "/teams/1");

            var deleted = await unitRoutes.Send("DELETE", "/levels/1/units/1");

            using (Assert.EnterMultipleScope())
            {
                Then.Answers(deleted, deletedAtOld, "the delete of leaf unit 1 at level 1", "the answer of the old address");
                Then.TheUnitIsStored(unitRoutes, UnitId.ForTeam(1), false, "leaf unit 1 was deleted at level 1");
                Then.TheUnitIsStored(unitRoutes, UnitId.ForPortfolio(1), true, "upper unit 1 carries the number of the deleted leaf unit but sits on level 2");
                Then.TheUnitIsStored(unitRoutes, UnitId.ForTeam(2), true, "leaf unit 2 was not named");
            }
        }

        [Test]
        public async Task A_client_asks_the_unit_of_one_level_to_refresh_and_only_that_unit_is_fetched_again()
        {
            var atOldUpper = await oldRoutes.Send("POST", "/portfolios/1/refresh");
            var atOldLeaf = await oldRoutes.Send("POST", "/teams/1");

            var upper = await unitRoutes.Send("POST", "/levels/2/units/1/refresh");
            var leaf = await unitRoutes.Send("POST", "/levels/1/units/1/refresh");
            var noLevel = await unitRoutes.Send("POST", "/levels/3/units/1/refresh");
            var noUnit = await unitRoutes.Send("POST", "/levels/2/units/99/refresh");
            var noLeaf = await unitRoutes.Send("POST", "/levels/1/units/99/refresh");

            using (Assert.EnterMultipleScope())
            {
                Then.Answers(upper, atOldUpper, "the refresh of upper unit 1 at level 2", "the answer of the old address");
                Then.Answers(leaf, atOldLeaf, "the refresh of leaf unit 1 at level 1", "the answer of the old address");
                Then.IsNotFound(noLevel, "a refresh at level 3");
                Then.IsNotFound(noUnit, "a refresh of upper unit 99");
                Then.IsNotFound(noLeaf, "a refresh of leaf unit 99");
                Then.TheRefreshesAsked(unitRoutes, [UnitId.ForPortfolio(1), UnitId.ForTeam(1)], oldRoutes);
            }
        }

        [Test]
        public async Task A_client_reads_the_items_of_a_leaf_unit_and_an_upper_unit_at_their_own_level()
        {
            var leafBefore = await oldRoutes.Send("GET", "/teams/1/feature-list");
            var upperBefore = await oldRoutes.Send("GET", "/portfolios/1/feature-list");

            var leaf = await unitRoutes.Send("GET", "/levels/1/units/1/items");
            var upper = await unitRoutes.Send("GET", "/levels/2/units/1/items");
            var noLevel = await unitRoutes.Send("GET", "/levels/3/units/1/items");
            var noUnit = await unitRoutes.Send("GET", "/levels/2/units/99/items");

            using (Assert.EnterMultipleScope())
            {
                Then.Answers(leaf, leafBefore, "level 1 unit 1 items", "the items the old feature list of the leaf unit gives");
                Then.Answers(upper, upperBefore, "level 2 unit 1 items", "the items the old feature list of the upper unit gives");
                Then.IsNotFound(noLevel, "an items read at level 3");
                Then.IsNotFound(noUnit, "an items read of upper unit 99");
            }
        }

        [Test]
        public async Task A_client_lists_the_units_of_a_level_as_the_old_lists_do()
        {
            var leavesBefore = await oldRoutes.Send("GET", "/teams");
            var uppersBefore = await oldRoutes.Send("GET", "/portfolios");

            var leaves = await unitRoutes.Send("GET", "/levels/1/units");
            var uppers = await unitRoutes.Send("GET", "/levels/2/units");
            var noLevel = await unitRoutes.Send("GET", "/levels/3/units");

            using (Assert.EnterMultipleScope())
            {
                Then.Answers(leaves, leavesBefore, "the list of level 1", "the list of the old leaf unit route");
                Then.Answers(uppers, uppersBefore, "the list of level 2", "the list of the old upper unit route");
                Then.TheBodyListsNames(leaves, World.LeafUnitName, "Support crew");
                Then.TheBodyListsNames(uppers, World.UpperUnitName, "Platform");
                Then.IsNotFound(noLevel, "a list at level 3");
            }
        }

        [Test]
        public async Task A_client_creates_a_unit_on_a_level_and_it_is_stored_on_that_level_only()
        {
            var created = await CreatedAs(oldRoutes, "/portfolios", "/portfolios/1/settings", "Ocean");
            var createdAtLevel = await CreatedAs(unitRoutes, "/levels/2/units", "/levels/2/units/1/settings", "Ocean");
            var noLevel = await unitRoutes.Send("POST", "/levels/3/units", await unitRoutes.SettingsRenamedTo("/levels/2/units/1/settings", "Nobody", withoutId: true));
            var upperAfter = await unitRoutes.Send("GET", "/levels/2/units");
            var leafAfter = await unitRoutes.Send("GET", "/levels/1/units");

            using (Assert.EnterMultipleScope())
            {
                Then.Answers(createdAtLevel, created, "the create at level 2", "the answer of the old create");
                Then.TheBodyListsNames(upperAfter, World.UpperUnitName, "Platform", "Ocean");
                Then.TheBodyListsNames(leafAfter, World.LeafUnitName, "Support crew");
                Then.IsNotFound(noLevel, "a create at level 3");
            }
        }

        private static async Task<Answer> CreatedAs(World world, string collection, string settingsPath, string name)
            => await world.Send("POST", collection, await world.SettingsRenamedTo(settingsPath, name, withoutId: true));

        private static class Then
        {
            public static void Answers(Answer actual, Answer expected, string request, string expectedBecause)
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(actual.Status, Is.EqualTo(expected.Status),
                        $"WHAT: {request} answered {actual.Status} {actual.Body}, {expectedBecause} answers {expected.Status}. WHY: a client moving to the unit routes must get what the old routes gave for the same unit. HOW: answer the status of the old route and serve the unit on the level named in the address.");
                    Assert.That(JsonNode.DeepEquals(WithoutWhatEachDatabaseMints(Json(actual.Body)), WithoutWhatEachDatabaseMints(Json(expected.Body))), Is.True,
                        $"WHAT: {request} answered {actual.Body}, {expectedBecause} answers {expected.Body}. WHY: the body is what the client reads. HOW: answer the body the old route gives, field for field.");
                }
            }

            /// <summary>Each database mints its own concurrency token for a unit, so two worlds never hold the same one.</summary>
            private static JsonNode? WithoutWhatEachDatabaseMints(JsonNode? body)
            {
                switch (body)
                {
                    case JsonObject unit:
                        unit.Remove("concurrencyToken");
                        foreach (var member in unit.Select(pair => pair.Value).ToList())
                        {
                            WithoutWhatEachDatabaseMints(member);
                        }

                        break;
                    case JsonArray list:
                        foreach (var element in list)
                        {
                            WithoutWhatEachDatabaseMints(element);
                        }

                        break;
                }

                return body;
            }

            public static void TheBodyNames(Answer answer, string name)
                => Assert.That((Json(answer.Body) as JsonObject)?["name"]?.GetValue<string>(), Is.EqualTo(name),
                    $"WHAT: the answer {answer.Status} {answer.Body} does not name '{name}'. WHY: the number alone does not tell the units of two levels apart; the level in the address does. HOW: look the unit up on the level named in the address.");

            public static void TheBodyListsNames(Answer answer, params string[] names)
                => Assert.That((Json(answer.Body) as JsonArray)?.Select(unit => unit?["name"]?.GetValue<string>()) ?? [], Is.EquivalentTo(names),
                    $"WHAT: the answer {answer.Status} {answer.Body} does not list exactly {string.Join(", ", names)}. WHY: a level lists its own units and no others. HOW: list the units of the level in the address.");

            public static void IsNotFound(Answer answer, string request)
                => Assert.That(answer.Status, Is.EqualTo(404),
                    $"WHAT: {request} answered {answer.Status} {answer.Body}. WHY: no unit is there. HOW: answer 404 for a level or a number nobody has.");

            public static void TheUnitIsStored(World world, UnitId unit, bool stored, string because)
            {
                using var scope = world.Harness.NewScope();
                Assert.That(scope.ServiceProvider.GetRequiredService<IUnitReader>().Exists(unit), Is.EqualTo(stored),
                    $"WHAT: unit {unit.Number} of level {unit.Level} is {(stored ? "gone" : "still stored")}. WHY: {because}. HOW: delete exactly the unit the address names.");
            }

            public static void TheRefreshesAsked(World world, IReadOnlyList<UnitId> expected, World old)
            {
                Assert.That(world.Refreshed, Is.EqualTo(expected),
                    $"WHAT: the units fetched again were {string.Join(", ", world.Refreshed)}. WHY: the old routes asked for {string.Join(", ", old.Refreshed)}, one unit per request, and a number alone names two units. HOW: ask for the unit of the level in the address.");
            }

            public static JsonNode? JsonOf(string text) => Json(text);

            private static JsonNode? Json(string text)
            {
                try
                {
                    return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
                }
                catch (JsonException)
                {
                    return JsonValue.Create(text);
                }
            }
        }

        private sealed record Answer(int Status, string Body);

        private sealed class World : IDisposable
        {
            public const string LeafUnitName = "Payments crew";

            public const string UpperUnitName = "Roadmap";

            private static readonly JsonSerializerOptions AsTheRoutesRead = new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };

            private static readonly Lazy<IReadOnlyList<Route>> Routes = new(Route.AllOfTheProduct);

            private World(ServicePortHarness harness, List<UnitId> refreshed)
            {
                Harness = harness;
                Refreshed = refreshed;
            }

            public ServicePortHarness Harness { get; }

            public List<UnitId> Refreshed { get; }

            public static async Task<World> Seeded()
            {
                var refreshed = new List<UnitId>();
                var harness = UnitPorts.NewHarness(services =>
                {
                    services.AddScoped<IUnitLifecycle>(provider => ActivatorUtilities.CreateInstance<UnitLifecycleService>(new FallbackServices(provider)));
                    services.AddScoped<IUnitSettings>(provider => ActivatorUtilities.CreateInstance<UnitSettingsService>(new FallbackServices(provider)));
                    services.AddScoped<ILeafCapacityStore, Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.LeafCapacityStore>();
                    services.AddScoped<IUpdateQueueService>(provider => QueuedWork.RunningAtOnceOn(new FallbackServices(provider)));
                    services.AddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure.IConnectionMappingStore, Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence.ConnectionMappingStore>();
                    services.AddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure.IOrganisationStructureStore, Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence.OrganisationStructureStore>();
                    services.AddSingleton(EveryoneReadsEverything());
                    services.AddSingleton(NoDependenciesAreWaitedOn());
                    services.AddSingleton(NoForecastsAreHeld());
                    services.AddScoped(provider => UpperItemReaders.Built(provider));
                    services.AddSingleton(Mock.Of<IBlackoutPeriodService>(blackouts => blackouts.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()) == new List<BlackoutPeriod>()));
                    services.AddScoped<IDefaultSizeGuessStore, Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence.DefaultSizeGuessStore>();
                    services.AddSingleton(FeatureOrderingTestHelper.FollowingTheTracker());
                    services.AddScoped<Lighthouse.Backend.Services.Implementation.Repositories.FeatureRepository>();
                    services.AddScoped<IFeatureRepository>(provider => provider.GetRequiredService<Lighthouse.Backend.Services.Implementation.Repositories.FeatureRepository>());
                    services.AddScoped<IFeatureListReader>(provider => provider.GetRequiredService<Lighthouse.Backend.Services.Implementation.Repositories.FeatureRepository>());
                    services.AddScoped<IFeatureListService>(provider => ActivatorUtilities.CreateInstance<Lighthouse.Backend.Services.Implementation.FeatureListService>(new FallbackServices(provider)));
                    services.AddSingleton<ProblemDetailsFactory, DefaultProblemDetailsFactory>();
                    services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow));
                    services.AddSingleton<IUnitRefresh>(new RefreshesWritten(refreshed));
                });
                var connection = await UnitPorts.AConnection(harness);
                await UnitPorts.Stored(harness, context =>
                {
                    context.Teams.Add(UnitPorts.ATeam(1, LeafUnitName, connection));
                    context.Teams.Add(UnitPorts.ATeam(2, "Support crew", connection));
                    context.Portfolios.Add(UnitPorts.APortfolio(1, UpperUnitName, connection));
                    context.Portfolios.Add(UnitPorts.APortfolio(2, "Platform", connection));
                });

                using (var scope = harness.NewScope())
                {
                    await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.ExecuteSqlRawAsync("UPDATE \"UnitCounter\" SET \"Next\" = 10 WHERE \"Id\" = 1");
                }

                return new World(harness, refreshed);
            }

            public void Dispose() => Harness.Dispose();

            private static Lighthouse.Backend.Modules.Access.Contracts.IRbacAdministrationService EveryoneReadsEverything()
            {
                var rbac = new Mock<Lighthouse.Backend.Modules.Access.Contracts.IRbacAdministrationService>();
                rbac.Setup(access => access.GetReadableTeamIdsAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync((System.Security.Claims.ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => (IReadOnlyList<int>)[.. ids]);
                rbac.Setup(access => access.GetReadableUpperUnitIdsAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync((System.Security.Claims.ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => (IReadOnlyList<int>)[.. ids]);
                return rbac.Object;
            }

            private static IItemForecastReader NoForecastsAreHeld()
            {
                var forecasts = new Mock<IItemForecastReader>();
                forecasts.Setup(reader => reader.ForecastsOf(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<ForecastParts>()))
                    .ReturnsAsync(new Dictionary<int, ItemForecast>());
                return forecasts.Object;
            }

            private static IDependencyDecision NoDependenciesAreWaitedOn()
            {
                var decision = new Mock<IDependencyDecision>();
                decision.Setup(about => about.About(It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<IReadOnlyDictionary<int, ItemForecast>>(), It.IsAny<IReadOnlyDictionary<int, int>?>()))
                    .Returns(new HonouredDependencies([]));
                return decision.Object;
            }

            /// <summary>The settings the client reads at an address, as the body of the save that renames the unit.</summary>
            public async Task<string> SettingsRenamedTo(string settingsPath, string name, bool withoutId = false)
            {
                var read = await Send("GET", settingsPath);
                if (Then.JsonOf(read.Body) is not JsonObject settings)
                {
                    return "{}";
                }

                settings["name"] = name;
                if (withoutId)
                {
                    settings["id"] = 0;
                }

                return settings.ToJsonString();
            }

            public async Task<Answer> Send(string method, string path, string? body = null)
            {
                var asked = path.Trim('/').Split('/');
                var route = Routes.Value.FirstOrDefault(candidate => candidate.HttpMethod == method && candidate.Matches(asked));
                if (route is null)
                {
                    throw new AssertionException($"WHAT: no controller answers {method} {path}. WHY: the route is part of the unit routes a client uses. HOW: serve it from the unit controller with the route and verb attributes.");
                }

                using var scope = Harness.NewScope();
                var services = new FallbackServices(scope.ServiceProvider);
                var controller = (ControllerBase)ActivatorUtilities.CreateInstance(services, route.Controller);
                controller.ControllerContext = new ControllerContext(new ActionContext(
                    new DefaultHttpContext { RequestServices = services },
                    new RouteData(),
                    new ControllerActionDescriptor()));

                var result = await route.Invoke(controller, asked, body, AsTheRoutesRead);
                return Answered(result);
            }

            private static Answer Answered(IActionResult result)
            {
                var status = result switch
                {
                    IStatusCodeActionResult { StatusCode: { } code } => code,
                    ObjectResult => 200,
                    ForbidResult => 403,
                    _ => throw new InvalidOperationException($"The route answered {result.GetType().Name}, which this scenario cannot read as a status."),
                };

                return new Answer(status, result is ObjectResult { Value: { } value } ? JsonSerializer.Serialize(value, AsTheRoutesRead) : string.Empty);
            }
        }

        private static class QueuedWork
        {
            /// <summary>A queue that runs what it is handed at once, on the scope that asked, so an awaited update has happened when the call returns.</summary>
            public static IUpdateQueueService RunningAtOnceOn(IServiceProvider scope)
            {
                var queue = new Mock<IUpdateQueueService>();
                queue.Setup(service => service.EnqueueAndAwaitAsync(It.IsAny<UpdateType>(), It.IsAny<int>(), It.IsAny<Func<IServiceProvider, Task>>(), It.IsAny<CancellationToken>()))
                    .Returns((UpdateType _, int _, Func<IServiceProvider, Task> work, CancellationToken _) => work(scope));
                return queue.Object;
            }
        }

        private sealed class RefreshesWritten(List<UnitId> written) : IUnitRefresh
        {
            public void TriggerUpdate(UnitId unit) => written.Add(unit);
        }

        /// <summary>The container of the port, and a loose stand-in for whatever a controller takes that the scenario does not read.</summary>
        private sealed class FallbackServices(IServiceProvider registered) : IServiceProvider
        {
            public object? GetService(Type serviceType)
            {
                if (registered.GetService(serviceType) is { } found)
                {
                    return found;
                }

                if (serviceType.IsInterface)
                {
                    return ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(serviceType))!).Object;
                }

                return serviceType.IsClass && !serviceType.IsAbstract ? ActivatorUtilities.CreateInstance(this, serviceType) : null;
            }
        }

        /// <summary>One address a controller of the product answers: its method, its path in parts and the action behind it.</summary>
        private sealed record Route(string HttpMethod, string[] Parts, Type Controller, MethodInfo Action)
        {
            private static readonly string[] Prefix = ["api", "latest"];

            public static IReadOnlyList<Route> AllOfTheProduct()
                => [.. typeof(Lighthouse.Backend.API.LevelsController).Assembly.GetTypes()
                    .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)
                    .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                        .SelectMany(action => RoutesOf(type, action)))];

            public bool Matches(string[] asked)
                => asked.Length == Parts.Length && Parts.Zip(asked).All(pair => pair.First.StartsWith('{') || string.Equals(pair.First, pair.Second, StringComparison.OrdinalIgnoreCase));

            public async Task<IActionResult> Invoke(ControllerBase controller, string[] asked, string? body, JsonSerializerOptions options)
            {
                var numbers = Parts.Zip(asked).Where(pair => pair.First.StartsWith('{')).Select(pair => int.Parse(pair.Second)).ToQueue();
                var arguments = Action.GetParameters().Select(parameter =>
                    parameter.ParameterType == typeof(int) ? numbers.Dequeue()
                    : parameter.ParameterType == typeof(CancellationToken) ? CancellationToken.None
                    : JsonSerializer.Deserialize(body ?? "{}", parameter.ParameterType, options)).ToArray();

                var returned = Action.Invoke(controller, arguments);
                if (returned is Task task)
                {
                    await task;
                    returned = task.GetType().GetProperty("Result")!.GetValue(task);
                }

                return returned switch
                {
                    IConvertToActionResult convertible => convertible.Convert(),
                    IActionResult result => result,
                    { } value => new OkObjectResult(value),
                    _ => throw new InvalidOperationException($"{Controller.Name}.{Action.Name} returned {returned?.GetType().Name}, which is no answer."),
                };
            }

            private static IEnumerable<Route> RoutesOf(Type controller, MethodInfo action)
            {
                var classTemplates = controller.GetCustomAttributes<RouteAttribute>().Select(route => route.Template.Replace("[controller]", controller.Name.Replace("Controller", string.Empty), StringComparison.Ordinal)).Where(template => (template == "api/latest" || template.StartsWith("api/latest/")));
                foreach (var verb in action.GetCustomAttributes().OfType<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>())
                {
                    foreach (var classTemplate in classTemplates)
                    {
                        var full = string.IsNullOrEmpty(verb.Template) ? classTemplate : $"{classTemplate}/{verb.Template}";
                        var parts = full.Split('/').Skip(Prefix.Length).Select(part => (part.StartsWith('{') && part.EndsWith('}')) ? "{}" : part).ToArray();
                        yield return new Route(verb.HttpMethods.First(), parts, controller, action);
                    }
                }
            }
        }
    }

    internal static class QueueExtensions
    {
        public static Queue<T> ToQueue<T>(this IEnumerable<T> source) => new(source);
    }
}
