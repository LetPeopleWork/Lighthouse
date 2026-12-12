using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What a caller sees on the wire when a Team or a Portfolio reads item types its connection lists for its level:
    /// the settings answer its types in the connection's spelling and whether it needs item types, a save naming a
    /// type the connection does not list is answered 400 with a code naming why, and asking to refresh a unit that
    /// needs item types is answered 409. Checking a unit's settings before a save gives the save's answer and writes
    /// no list, and two people adding a Team at the same moment to a connection still on its create defaults lose no
    /// type: one Team is added, the other person is told someone else changed it first, and nothing of theirs is saved.
    /// </summary>
    public class UnmappedItemTypeWireContractTest : WireContractTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const string AddedJira = "letpeoplework-2.atlassian.net";

        private static readonly string[] TheCreateDefaultsOfATeamLevel = ["User Story", "Bug"];

        private readonly SavesOfAListHeldUntilBothArrive savesOfAList = new();

        private static readonly string[] JustBug = ["Bug"];

        private readonly Dictionary<string, int> unitThatReadsTypes = [];

        private readonly Dictionary<string, int> unitThatNeedsItemTypes = [];

        private int payments;

        private int search;

        private int growth;

        // The free licence allows one Portfolio, and the refusals are pinned on two: one that reads types and one
        // that needs them. The tracker is asked only by a check that passed the item types, and it accepts; two saves
        // that write a connection's list can be held until both have read it.
        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => unchanged.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ => PortDoubles.PremiumLicence());
                services.RemoveAll<IWorkTrackingConnectorFactory>();
                services.AddSingleton(ATrackerThatAcceptsEverySetting());
                services.ConfigureDbContext<LighthouseAppContext>((_, options) => options.AddInterceptors(savesOfAList));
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

        [TestCase("teams", "User Story", "team-item-type-not-on-level")]
        [TestCase("portfolios", "Epic", "portfolio-item-type-not-on-level")]
        public async Task Checking_a_units_settings_with_a_type_its_connection_does_not_list_is_answered_400_and_writes_no_list(string units, string listed, string code)
        {
            var settings = await SettingsOf(units, unitThatReadsTypes[units]);
            settings["workItemTypes"] = new JsonArray(listed, "Spike");
            var listsBefore = await TheLists();

            using var response = await Client.PostAsync($"/api/latest/{units}/validate", Json(settings));
            var problem = await ProblemIn(response);
            var listsAfter = await TheLists();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), $"WHAT: checking the {units} settings answered {(int)response.StatusCode}. WHY: the check before a save answers as the save will, and the save refuses a type the connection does not list. HOW: answer 400 before asking the tracker.");
                Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo(code), $"WHAT: the refusal carries code {problem?["code"]?.ToJsonString() ?? "none"}. WHY: the form tells this refusal from others by its code. HOW: set code {code}.");
                Assert.That(Describe(listsAfter), Is.EqualTo(Describe(listsBefore)), "WHAT: checking the settings changed a connection's list. WHY: a check writes nothing. HOW: read the list without writing it.");
            }
        }

        [TestCase("teams", "Story")]
        [TestCase("portfolios", "Feature")]
        public async Task Checking_a_units_settings_on_a_connection_still_on_its_create_defaults_is_answered_OK_and_writes_no_list(string units, string unlisted)
        {
            var addedJira = GivenAJiraConnectionIsAddedAfterTheUpgrade();
            var settings = await SettingsOf(units, unitThatReadsTypes[units]);
            settings["workTrackingSystemConnectionId"] = addedJira;
            settings["workItemTypes"] = new JsonArray(unlisted);

            using var response = await Client.PostAsync($"/api/latest/{units}/validate", Json(settings));
            var body = await response.Content.ReadAsStringAsync();
            var listsOfTheAddedConnection = (await TheLists()).Count(list => list.ConnectionId == addedJira);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: checking the {units} settings reading {unlisted} on {AddedJira} answered {(int)response.StatusCode} {body}. WHY: a connection still on its create defaults takes the types a unit names, and the check answers as the save will. HOW: accept the types and ask the tracker.");
                Assert.That(listsOfTheAddedConnection, Is.Zero, $"WHAT: after the check {AddedJira} has {listsOfTheAddedConnection} lists. WHY: a check writes nothing; the list is written with the first unit saved on the connection. HOW: read the create defaults without storing them.");
            }
        }

        [TestCase("", TestName = "Two_Teams_added_at_once_to_a_connection_with_no_list_yet_keep_one_list_and_lose_no_type")]
        [TestCase("Story", TestName = "Two_Teams_added_at_once_to_a_connection_whose_Team_level_is_still_on_its_create_defaults_keep_one_list_and_lose_no_type")]
        public async Task Two_Teams_added_at_once_keep_one_list_lose_no_type_and_the_later_one_is_told_someone_else_changed_it_first(string typeAnEarlierTeamAdded)
        {
            var addedJira = GivenAJiraConnectionIsAddedAfterTheUpgrade();
            var teamsBefore = await GivenATeamWasAddedReading(addedJira, typeAnEarlierTeamAdded);

            var answers = await WhenTwoTeamsAreAddedAtOnce(addedJira, ("Activation", "Task"), ("Discovery", "Spike"));

            await ThenOneTeamWasAddedAndTheOtherToldSomeoneElseChangedTheListFirst(answers, addedJira, [.. TheCreateDefaultsOfATeamLevel, .. TypesNamed(typeAnEarlierTeamAdded)], teamsBefore);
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

        private int GivenAJiraConnectionIsAddedAfterTheUpgrade()
        {
            using var scope = NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            connection.Name = AddedJira;
            dbContext.WorkTrackingSystemConnections.Add(connection);
            dbContext.SaveChanges();
            return connection.Id;
        }

        private async Task<string[]> GivenATeamWasAddedReading(int connectionId, string type)
        {
            if (type.Length == 0)
            {
                return [];
            }

            var answer = await TeamAdded(connectionId, ("Onboarding", type));
            Assert.That(answer.Status, Is.EqualTo(HttpStatusCode.OK), $"Adding Team Onboarding reading {type} to {AddedJira} answered {(int)answer.Status} {answer.Code}, so the two saves have no level on its create defaults to start from.");
            return ["Onboarding"];
        }

        private async Task<TeamAddedAnswer[]> WhenTwoTeamsAreAddedAtOnce(int connectionId, (string Name, string Type) first, (string Name, string Type) second)
        {
            savesOfAList.HoldTheNextTwo();
            try
            {
                return await Task.WhenAll(TeamAdded(connectionId, first), TeamAdded(connectionId, second));
            }
            finally
            {
                savesOfAList.LetEverySavePass();
            }
        }

        private async Task ThenOneTeamWasAddedAndTheOtherToldSomeoneElseChangedTheListFirst(TeamAddedAnswer[] answers, int connectionId, string[] listedBefore, string[] teamsBefore)
        {
            var added = answers.Where(answer => answer.Status == HttpStatusCode.OK).ToList();
            var refused = answers.Where(answer => answer.Status == HttpStatusCode.Conflict && answer.Code == "concurrency-conflict").ToList();
            var described = string.Join("; ", answers.Select(answer => $"{answer.Name} reading {answer.Type}: {(int)answer.Status} {answer.Code ?? "no code"}"));
            var lists = (await TheLists()).Where(list => list.ConnectionId == connectionId).ToList();
            string[] teamLevel = lists.Count == 1 ? [.. lists[0].TypesByLevel.GetValueOrDefault(LevelId.Team.ToString(), [])] : [];
            var teams = TeamsOn(connectionId);
            string[] expectedLevel = added.Count == 1 ? [.. listedBefore, added[0].Type] : ["one saved Team's type"];
            string[] expectedTeams = added.Count == 1 ? [.. teamsBefore, added[0].Name] : ["one saved Team"];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(added, Has.Count.EqualTo(1), $"WHAT: of the two Teams added at once, {described}. WHY: both read the connection's list before either was saved, so only one may be saved on it. HOW: save the first and answer the second 409.");
                Assert.That(refused, Has.Count.EqualTo(1), $"WHAT: of the two Teams added at once, {described}. WHY: the person whose save lost the race must learn that someone else changed the list first, not see a server error. HOW: answer the later save 409 with code concurrency-conflict.");
                Assert.That(lists, Has.Count.EqualTo(1), $"WHAT: {AddedJira} has {lists.Count} lists after the two saves. WHY: a connection holds one list. HOW: write the create defaults once.");
                Assert.That(teamLevel, Is.EqualTo(expectedLevel), $"WHAT: the Team level of {AddedJira} lists [{string.Join(", ", teamLevel)}] after {described}. WHY: the saved Team's type is kept and the refused Team's type is not added. HOW: refuse the save that read the list before the other was written, instead of writing over it.");
                Assert.That(teams, Is.EqualTo(expectedTeams), $"WHAT: {AddedJira} holds the Teams [{string.Join(", ", teams)}] after {described}. WHY: a refused save saves nothing of its Team. HOW: save the Team and the list in one go, and keep neither when the list was changed first.");
            }
        }

        private async Task<TeamAddedAnswer> TeamAdded(int connectionId, (string Name, string Type) team)
        {
            var settings = await SettingsOf(payments);
            settings["id"] = 0;
            settings["name"] = team.Name;
            settings["workTrackingSystemConnectionId"] = connectionId;
            settings["workItemTypes"] = new JsonArray(team.Type);

            HttpResponseMessage response;
            try
            {
                response = await Client.PostAsync("/api/latest/teams", Json(settings));
            }
            catch (Exception escaped) when (escaped is not AssertionException)
            {
                // The test host hands an error the product did not answer to the caller instead of a 500.
                return new TeamAddedAnswer(team.Name, team.Type, HttpStatusCode.InternalServerError, $"server error {escaped.GetType().Name}: {escaped.InnerException?.Message ?? escaped.Message}");
            }

            using var _ = response;
            var body = await response.Content.ReadAsStringAsync();
            var code = response.IsSuccessStatusCode || !body.TrimStart().StartsWith('{') ? null : JsonNode.Parse(body)?["code"]?.GetValue<string>();
            return new TeamAddedAnswer(team.Name, team.Type, response.StatusCode, code);
        }

        private async Task<IReadOnlyList<ConnectionMappingView>> TheLists()
        {
            using var scope = NewScope();
            return await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Mappings(CancellationToken.None);
        }

        private static string Describe(IEnumerable<ConnectionMappingView> lists)
            => string.Join("; ", lists.OrderBy(list => list.ConnectionId).Select(list =>
                $"{list.ConnectionId}: {string.Join(" | ", list.TypesByLevel.OrderBy(level => level.Key, StringComparer.Ordinal).Select(level => $"{level.Key} [{string.Join(", ", level.Value)}]"))}"));

        private string[] TeamsOn(int connectionId)
        {
            using var scope = NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.AsNoTracking()
                .Where(team => team.WorkTrackingSystemConnectionId == connectionId).OrderBy(team => team.Id).Select(team => team.Name)];
        }

        private static string[] TypesNamed(string type) => type.Length == 0 ? [] : [type];

        private static StringContent Json(JsonObject settings) => new(settings.ToJsonString(), Encoding.UTF8, "application/json");

        private static IWorkTrackingConnectorFactory ATrackerThatAcceptsEverySetting()
        {
            var tracker = new Mock<IWorkTrackingConnector>();
            tracker.Setup(each => each.ValidateTeamSettings(It.IsAny<TeamOnItsConnection>())).ReturnsAsync(new ConnectionValidationResult { IsValid = true });
            tracker.Setup(each => each.ValidatePortfolioSettings(It.IsAny<PortfolioOnItsConnection>())).ReturnsAsync(new ConnectionValidationResult { IsValid = true });
            var trackers = new Mock<IWorkTrackingConnectorFactory>();
            trackers.Setup(each => each.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(tracker.Object);
            return trackers.Object;
        }

        private sealed record TeamAddedAnswer(string Name, string Type, HttpStatusCode Status, string? Code);

        /// <summary>
        /// Holds a save that writes a connection's item-type list until a second such save arrives, so that both have
        /// read the list before either writes it, as two people saving at the same moment would. A product that lets
        /// only one such save run at a time never sends the second while the first waits, and the first goes on after
        /// a few seconds.
        /// </summary>
        private sealed class SavesOfAListHeldUntilBothArrive : SaveChangesInterceptor
        {
            private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

            private TaskCompletionSource? bothArrived;

            private int arrived;

            public void HoldTheNextTwo()
            {
                Interlocked.Exchange(ref arrived, 0);
                Volatile.Write(ref bothArrived, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
            }

            public void LetEverySavePass() => Interlocked.Exchange(ref bothArrived, null)?.TrySetResult();

            public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
            {
                var gate = Volatile.Read(ref bothArrived);
                if (gate is null || !WritesAList(eventData.Context))
                {
                    return result;
                }

                var position = Interlocked.Increment(ref arrived);
                if (position == 2)
                {
                    gate.TrySetResult();
                }

                if (position <= 2)
                {
                    await Task.WhenAny(gate.Task, Task.Delay(Patience, cancellationToken));
                }

                return result;
            }

            private static bool WritesAList(DbContext? context)
                => context is not null && context.ChangeTracker.Entries().Any(entry =>
                    entry.State is EntityState.Added or EntityState.Modified
                    && entry.Metadata.GetTableName() is "ConnectionMappings" or "ConnectionLevelMappings");
        }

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
