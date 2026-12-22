using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What the Connection mapping tab sends and reads for one level's write-back mappings, and what the connection
    /// save means for them when a client still sends the list or sends none.
    /// </summary>
    public class ConnectionWriteBackMappingsWireContractTest : WireContractTest
    {
        private const string Mappings = "writeBackMappingDefinitions";

        private const string Connections = "/api/latest/worktrackingsystemconnections";

        private static readonly string[] TheNamesOfTheAnswer = ["mappings", "concurrencyToken"];

        private static readonly string[] TheNamesOfAMapping = ["id", "valueSource", "appliesTo", "additionalFieldDefinitionId", "targetValueType", "dateFormat"];

        private static readonly string[] AsSeeded = ["Team:WorkItemAgeCycleTime:Story Points", "Portfolio:FeatureSize:Caused by"];

        private static readonly string[] WithAForecastOnTheTeams = ["Team:WorkItemAgeCycleTime:Story Points", "Team:ForecastPercentile85:Caused by", "Portfolio:FeatureSize:Caused by"];

        private static readonly string[] OnlyThePortfolios = ["Portfolio:FeatureSize:Caused by"];

        private static readonly string[] TheTwoScopes = ["\"Team\"", "\"Portfolio\""];

        private static readonly string[] TheScopesOfThreeLevels = ["\"Team\"", "\"Portfolio\"", "left out"];

        private bool premium;

        private int connectionId;

        public enum TheRefusal
        {
            SomeoneElseSavedFirst,
            AddingWithoutPremium,
            NoSuchField,
            NoSuchConnection,
        }

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged).WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ILicenseService>();
                var licence = new Mock<ILicenseService>();
                licence.Setup(service => service.CanUsePremiumFeatures()).Returns(() => premium);
                services.AddSingleton(licence.Object);

                var connector = new Mock<IWorkTrackingConnector>();
                connector.Setup(tracker => tracker.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
                connector.Setup(tracker => tracker.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>())).ReturnsAsync(ConnectionValidationResult.Success());
                services.RemoveAll<IWorkTrackingConnectorFactory>();
                services.AddSingleton(Mock.Of<IWorkTrackingConnectorFactory>(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()) == connector.Object));
            }));

        [SetUp]
        public async Task AJiraConnectionWritesBackOnBothLevels()
        {
            premium = true;
            using var scope = NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            connection.Name = "Jira prod";
            connection.AdditionalFieldDefinitions.Clear();
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = "Story Points", Reference = "customfield_10016" });
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = "Caused by", Reference = "customfield_10500" });
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();
            connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition { AppliesTo = WriteBackAppliesTo.Team, ValueSource = WriteBackValueSource.WorkItemAgeCycleTime, AdditionalFieldDefinitionId = connection.AdditionalFieldDefinitions[0].Id });
            connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition { AppliesTo = WriteBackAppliesTo.Portfolio, ValueSource = WriteBackValueSource.FeatureSize, AdditionalFieldDefinitionId = connection.AdditionalFieldDefinitions[1].Id });
            await context.SaveChangesAsync();
            connectionId = connection.Id;
        }

        [TestCase("latest")]
        [TestCase("v1")]
        public async Task A_System_Admin_reads_the_mappings_and_saves_one_level_s_list_with_the_version(string version)
        {
            var route = $"/api/{version}/worktrackingsystemconnections/{connectionId}/write-back-mappings";

            var read = await ReadTheMappings(route);
            var answered = read["mappings"]!.AsArray();
            var names = answered[0]!.AsObject().Select(property => property.Key).ToArray();
            var scopes = answered.Select(mapping => mapping!["appliesTo"]!.ToJsonString()).ToArray();
            var save = SaveOfTheTeams(read, AForecastInto(CausedById()));
            using var response = await Client.AsSystemAdmin().PutAsync($"{route}/Team", JsonContent.Create(save));
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(read.Select(property => property.Key), Is.EquivalentTo(TheNamesOfTheAnswer), "WHAT: the read answers other names. WHY: the tab reads these. HOW: answer mappings and concurrencyToken.");
            Assert.That(names, Is.EquivalentTo(TheNamesOfAMapping), "WHAT: a mapping is answered under other names. WHY: the tab reads these. HOW: answer the mapping as the connection does.");
            Assert.That(scopes, Is.EquivalentTo(TheTwoScopes), "WHAT: the scopes came otherwise. WHY: each block picks its own by name. HOW: answer the name.");
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the save answered {(int)response.StatusCode} {body}. WHY: nothing stands against it. HOW: store the level's list.");
            Assert.That(StoredMappings(), Is.EquivalentTo(WithAForecastOnTheTeams), "WHAT: the sent list was not stored beside the other level. WHY: that is the save. HOW: the route names the level.");
            Assert.That(StoredTeamMappingIds(), Does.Contain(TeamMappingId(read)), "WHAT: the mapping sent back was stored under a new id. WHY: it is the same mapping. HOW: keep the id of a stored mapping.");
        }

        [TestCase(TheRefusal.SomeoneElseSavedFirst, HttpStatusCode.Conflict)]
        [TestCase(TheRefusal.AddingWithoutPremium, HttpStatusCode.Forbidden)]
        [TestCase(TheRefusal.NoSuchField, HttpStatusCode.BadRequest)]
        [TestCase(TheRefusal.NoSuchConnection, HttpStatusCode.NotFound)]
        public async Task Each_refusal_of_a_level_s_save_has_its_status_and_stores_nothing(TheRefusal refusal, HttpStatusCode status)
        {
            var route = $"{Connections}/{connectionId}/write-back-mappings";
            var save = SaveOfTheTeams(await ReadTheMappings(route), AForecastInto(refusal == TheRefusal.NoSuchField ? 987654 : CausedById()));
            switch (refusal)
            {
                case TheRefusal.SomeoneElseSavedFirst:
                    save["concurrencyToken"] = Guid.NewGuid().ToString();
                    break;
                case TheRefusal.AddingWithoutPremium:
                    premium = false;
                    break;
                case TheRefusal.NoSuchConnection:
                    route = $"{Connections}/987654/write-back-mappings";
                    break;
            }

            using var response = await Client.AsSystemAdmin().PutAsync($"{route}/Team", JsonContent.Create(save));
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(status), $"WHAT: it answered {(int)response.StatusCode} {body}. WHY: the tab tells the refusals apart. HOW: answer {(int)status}.");
            if (refusal == TheRefusal.NoSuchField)
            {
                Assert.That(body, Does.Contain("987654"), $"WHAT: the refusal reads '{body}'. WHY: the admin must learn what to change. HOW: answer the reasons.");
            }

            if (refusal == TheRefusal.SomeoneElseSavedFirst)
            {
                Assert.That(JsonNode.Parse(body)!["code"]?.GetValue<string>(), Is.EqualTo("connection-changed-meanwhile"), $"WHAT: the conflict reads '{body}'. WHY: a client tells this refusal by its code. HOW: answer the code of a changed connection.");
            }

            Assert.That(StoredMappings(), Is.EquivalentTo(AsSeeded), "WHAT: the refused save changed the mappings. WHY: a refused save writes nothing. HOW: decide before storing.");
        }

        [TestCase("mappings", false)]
        [TestCase("mappings", true)]
        [TestCase("concurrencyToken", false)]
        [TestCase("concurrencyToken", true)]
        public async Task A_save_without_the_list_or_the_version_is_refused_and_stores_nothing(string member, bool sentAsNull)
        {
            var route = $"{Connections}/{connectionId}/write-back-mappings";
            var save = SaveOfTheTeams(await ReadTheMappings(route));
            save["mappings"] = new JsonArray();
            save.Remove(member);
            if (sentAsNull)
            {
                save[member] = null;
            }

            using var response = await Client.AsSystemAdmin().PutAsync($"{route}/Team", JsonContent.Create(save));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), $"WHAT: it answered {(int)response.StatusCode}. WHY: neither may be assumed, and only a present empty list removes. HOW: require {member}.");
            Assert.That(StoredMappings(), Is.EquivalentTo(AsSeeded), "WHAT: the refused save changed the mappings. WHY: a refused save writes nothing. HOW: refuse the body first.");
        }

        [Test]
        public async Task Without_Premium_a_level_s_save_that_only_removes_is_accepted()
        {
            var route = $"{Connections}/{connectionId}/write-back-mappings";
            var save = SaveOfTheTeams(await ReadTheMappings(route));
            save["mappings"] = new JsonArray();
            premium = false;

            using var response = await Client.AsSystemAdmin().PutAsync($"{route}/Team", JsonContent.Create(save));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: it answered {(int)response.StatusCode}. WHY: a mapping left over from a Premium time must be removable. HOW: accept a save that only removes.");
            Assert.That(StoredMappings(), Is.EquivalentTo(OnlyThePortfolios), "WHAT: the mapping was not removed, or another one was. WHY: that is the delete. HOW: replace only that level.");
        }

        [TestCase("GET", "")]
        [TestCase("PUT", "/Team")]
        public async Task A_signed_in_user_who_is_no_admin_can_neither_read_nor_save_the_mappings(string method, string level)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), $"{Connections}/{connectionId}/write-back-mappings{level}");
            if (method == "PUT")
            {
                request.Content = JsonContent.Create(new { mappings = Array.Empty<object>(), concurrencyToken = Guid.NewGuid() });
            }

            using var response = await Client.AsViewer().SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a viewer's {method} answered {(int)response.StatusCode}. WHY: connections are a System Admin's. HOW: guard it like the connection routes.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task Without_Premium_a_connection_save_that_sends_no_mapping_list_is_accepted_and_keeps_every_mapping(bool sentAsNull)
        {
            var connection = await ReadTheConnection();
            connection["name"] = "Jira live";
            connection.Remove(Mappings);
            if (sentAsNull)
            {
                connection[Mappings] = null;
            }

            premium = false;

            using var response = await SaveTheConnection(connection);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the connection save answered {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}. WHY: the connection page sends no mappings. HOW: read an absent list as leave them, with no licence question.");
            Assert.That(StoredName(), Is.EqualTo("Jira live"), "WHAT: the rename was not stored. WHY: that is the save. HOW: keep storing the rest.");
            Assert.That(StoredMappings(), Is.EquivalentTo(AsSeeded), "WHAT: saving the connection changed mappings. WHY: they are edited on Connection mapping. HOW: merge only a list that was sent.");
        }

        [Test]
        public async Task Without_Premium_a_connection_save_that_sends_an_empty_mapping_list_still_removes_them()
        {
            var connection = await ReadTheConnection();
            connection[Mappings] = new JsonArray();
            premium = false;

            using var response = await SaveTheConnection(connection);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: an older client's save was refused. WHY: it may still send the list for one release. HOW: merge it as before.");
            Assert.That(StoredMappings(), Is.Empty, "WHAT: an empty list did not remove the mappings. WHY: present and empty means none. HOW: tell it apart from absent.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task Without_Premium_a_connection_save_that_sends_mappings_is_refused_and_changes_nothing(bool oneLeftOut)
        {
            var connection = await ReadTheConnection();
            connection["name"] = "Jira live";
            if (oneLeftOut)
            {
                connection[Mappings]!.AsArray().RemoveAt(0);
            }

            premium = false;

            using var response = await SaveTheConnection(connection);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), "WHAT: a sent list was accepted without Premium. WHY: the old save keeps its rule. HOW: judge a list that was sent.");
            Assert.That(StoredName(), Is.EqualTo("Jira prod"), "WHAT: the refused save renamed the connection. WHY: a refused save writes nothing. HOW: decide before storing.");
            Assert.That(StoredMappings(), Is.EquivalentTo(AsSeeded), "WHAT: the refused save changed the mappings. WHY: a sent list is judged even when it only removes. HOW: refuse before merging.");
        }

        [Test]
        public async Task Without_Premium_a_connection_with_leftover_mappings_passes_the_check_when_no_list_is_sent()
        {
            var connection = await ReadTheConnection();
            connection.Remove(Mappings);
            premium = false;

            using var response = await Send(connection, "/validate");

            Assert.That(response.IsSuccessStatusCode, Is.True, $"WHAT: it answered {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}. WHY: the connection page checks before it saves. HOW: read an absent list as none.");
        }

        [TestCase("")]
        [TestCase("/validate")]
        public async Task Creating_or_checking_a_connection_reads_a_null_mapping_list_as_none(string action)
        {
            var connection = await ReadTheConnection();
            connection["id"] = 0;
            connection["name"] = "Jira new";
            connection[Mappings] = null;

            using var response = await Send(connection, action);

            Assert.That(response.IsSuccessStatusCode, Is.True, $"WHAT: it answered {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}. WHY: a connection with no mappings is ordinary. HOW: read null as empty.");
        }

        [Test]
        public async Task The_mapping_answer_names_the_write_back_each_of_its_levels_holds()
        {
            using (var scope = NewScope())
            {
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }

                var added = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(new LevelNames("Program", "Programs", "Initiative", "Initiatives"));
                Assert.That(added, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a third level must exist before the scenario's step; adding it answered {added}");
            }

            var body = await Client.AsSystemAdmin().GetStringAsync(new Uri($"/api/latest/connection-mappings/{connectionId}", UriKind.Relative));

            var scopes = JsonNode.Parse(body)!["levels"]!.AsArray().Select(level => level!.AsObject().TryGetPropertyValue("writeBackScope", out var scope) ? scope?.ToJsonString() ?? "null" : "left out").ToArray();

            Assert.That(scopes, Is.EqualTo(TheScopesOfThreeLevels), $"WHAT: the mapping came as {body}. WHY: the tab shows a write-back block by this member. HOW: answer writeBackScope by name on each level that has one and leave it out on the others.");
        }

        private static JsonObject AForecastInto(int fieldId) => new()
        {
            ["id"] = -1,
            ["valueSource"] = "ForecastPercentile85",
            ["additionalFieldDefinitionId"] = fieldId,
            ["targetValueType"] = "Date",
            ["dateFormat"] = null,
        };

        private static JsonObject SaveOfTheTeams(JsonObject read, params JsonObject[] added)
        {
            var entries = new JsonArray();
            foreach (var mapping in read["mappings"]!.AsArray().Where(mapping => mapping!["appliesTo"]!.GetValue<string>() == "Team"))
            {
                var entry = mapping!.DeepClone().AsObject();
                entry.Remove("appliesTo");
                entries.Add(entry);
            }

            foreach (var entry in added)
            {
                entries.Add(entry);
            }

            return new JsonObject { ["mappings"] = entries, ["concurrencyToken"] = read["concurrencyToken"]!.DeepClone() };
        }

        private async Task<JsonObject> ReadTheMappings(string route)
        {
            using var response = await Client.AsSystemAdmin().GetAsync(route);
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: reading the mappings answered {(int)response.StatusCode} {body}. WHY: every change starts from this read. HOW: serve {route}.");
            return JsonNode.Parse(body)!.AsObject();
        }

        private async Task<JsonObject> ReadTheConnection()
        {
            var body = await Client.AsSystemAdmin().GetStringAsync(new Uri($"{Connections}/{connectionId}", UriKind.Relative));
            var connection = JsonNode.Parse(body)!.AsObject();

            // As the connection page does, so the limit on additional fields never answers for the mappings.
            connection.Remove("additionalFieldDefinitions");
            return connection;
        }

        private async Task<HttpResponseMessage> SaveTheConnection(JsonObject connection)
        {
            using var content = new StringContent(connection.ToJsonString(), Encoding.UTF8, "application/json");
            return await Client.AsSystemAdmin().PutAsync(new Uri($"{Connections}/{connectionId}", UriKind.Relative), content);
        }

        private async Task<HttpResponseMessage> Send(JsonObject connection, string action)
        {
            using var content = new StringContent(connection.ToJsonString(), Encoding.UTF8, "application/json");
            return await Client.AsSystemAdmin().PostAsync(new Uri($"{Connections}{action}", UriKind.Relative), content);
        }

        private static int TeamMappingId(JsonObject read)
            => read["mappings"]!.AsArray().Single(mapping => mapping!["appliesTo"]!.GetValue<string>() == "Team")!["id"]!.GetValue<int>();

        private List<int> StoredTeamMappingIds()
            => Stored(connection => connection.WriteBackMappingDefinitions.Where(mapping => mapping.AppliesTo == WriteBackAppliesTo.Team).Select(mapping => mapping.Id).ToList());

        private int CausedById() => Stored(connection => connection.AdditionalFieldDefinitions.Single(field => field.DisplayName == "Caused by").Id);

        private string StoredName() => Stored(connection => connection.Name);

        private List<string> StoredMappings() => Stored(connection => connection.WriteBackMappingDefinitions
            .Select(mapping => $"{mapping.AppliesTo}:{mapping.ValueSource}:{connection.AdditionalFieldDefinitions.Single(field => field.Id == mapping.AdditionalFieldDefinitionId).DisplayName}")
            .ToList());

        private T Stored<T>(Func<WorkTrackingSystemConnection, T> read)
        {
            using var scope = NewScope();
            return read(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections
                .AsNoTracking()
                .Include(connection => connection.AdditionalFieldDefinitions)
                .Include(connection => connection.WriteBackMappingDefinitions)
                .Single(connection => connection.Id == connectionId));
        }
    }
}
