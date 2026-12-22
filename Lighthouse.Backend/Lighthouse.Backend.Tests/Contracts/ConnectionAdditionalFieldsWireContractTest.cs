using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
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
    /// What the Connection mapping tab sends and reads for a connection's Additional Fields, and what the connection
    /// save means for them when a client still sends the list, sends none, or removes a field there.
    /// </summary>
    public class ConnectionAdditionalFieldsWireContractTest : WireContractTest
    {
        private const string Fields = "additionalFieldDefinitions";

        private const string Connections = "/api/latest/worktrackingsystemconnections";

        private static readonly string[] TheNamesOfTheAnswer = ["fields", "concurrencyToken"];

        private static readonly string[] TheNamesOfAField = ["id", "displayName", "reference", "isPredefined"];

        private static readonly string[] AsSeeded = ["Story Points", "Caused by", "Flagged"];

        private static readonly string[] WithFixVersions = ["Story Points", "Caused by", "Flagged", "Fix Versions"];

        private static readonly string[] OnlyTheTrackers = ["Flagged"];

        private static readonly string[] RenamedAndAdded = ["Estimate", "Caused by", "Flagged", "Fix Versions"];

        private bool premium;

        private string? trackerRefusal;

        private int connectionId;

        public enum TheRefusal
        {
            SomeoneElseSavedFirst,
            TooManyFieldsForTheLicence,
            TheTrackerRefuses,
            TheFieldIsInUse,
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
                connector.Setup(tracker => tracker.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                    .ReturnsAsync(() => trackerRefusal is null ? ConnectionValidationResult.Success() : ConnectionValidationResult.Failure("field_not_found", trackerRefusal));
                services.RemoveAll<IWorkTrackingConnectorFactory>();
                services.AddSingleton(Mock.Of<IWorkTrackingConnectorFactory>(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()) == connector.Object));
            }));

        [SetUp]
        public async Task AJiraConnectionHoldsTwoFieldsAndTheTrackersOwn()
        {
            premium = true;
            trackerRefusal = null;
            using var scope = NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            connection.Name = "Jira prod";
            connection.AdditionalFieldDefinitions.Clear();
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = "Story Points", Reference = "customfield_10016" });
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = "Caused by", Reference = "customfield_10500" });
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = "Flagged", Reference = "customfield_10021", IsPredefined = true });
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();
            connectionId = connection.Id;
        }

        [TestCase("latest")]
        [TestCase("v1")]
        public async Task A_System_Admin_reads_the_fields_and_saves_them_back_with_the_version_and_the_update_choice(string version)
        {
            var route = $"/api/{version}/worktrackingsystemconnections/{connectionId}/additional-fields";

            var read = await ReadTheFields(route);
            var fields = read["fields"]!.AsArray();
            var names = fields[0]!.AsObject().Select(property => property.Key).ToArray();
            fields.Add(new JsonObject { ["id"] = -1, ["displayName"] = "Fix Versions", ["reference"] = "fixVersions", ["isPredefined"] = false });
            using var response = await Client.AsSystemAdmin().PutAsync(route, JsonContent.Create(SaveOf(read)));
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(read.Select(property => property.Key), Is.EquivalentTo(TheNamesOfTheAnswer), "WHAT: the read answers other names. WHY: the tab and the clients read these. HOW: answer fields and concurrencyToken.");
            Assert.That(names, Is.EquivalentTo(TheNamesOfAField), "WHAT: a field is answered under other names. WHY: the tab and the clients read these. HOW: answer the field as the connection does.");
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the save answered {(int)response.StatusCode} {body}. WHY: nothing stands against it. HOW: store and answer the fields.");
            Assert.That(StoredFields(), Is.EquivalentTo(WithFixVersions), "WHAT: the sent list was not stored. WHY: that is the save. HOW: hand it to the fields administration.");
        }

        [TestCase("concurrencyToken", null)]
        [TestCase("startUpdates", null)]
        [TestCase("startUpdates", "maybe")]
        public async Task A_save_without_the_version_or_a_yes_or_no_to_updating_is_refused_and_stores_nothing(string member, string? sent)
        {
            var route = $"{Connections}/{connectionId}/additional-fields";
            var save = SaveOf(await ReadTheFields(route));
            save["fields"] = new JsonArray();
            save.Remove(member);
            if (sent is not null)
            {
                save[member] = sent;
            }

            using var response = await Client.AsSystemAdmin().PutAsync(route, JsonContent.Create(save));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), $"WHAT: it answered {(int)response.StatusCode}. WHY: neither may be assumed. HOW: require {member}.");
            Assert.That(StoredFields(), Has.Count.EqualTo(3), "WHAT: the refused save changed the fields. WHY: a refused save writes nothing. HOW: refuse the body first.");
        }

        [TestCase(TheRefusal.SomeoneElseSavedFirst, HttpStatusCode.Conflict, null)]
        [TestCase(TheRefusal.TooManyFieldsForTheLicence, HttpStatusCode.Forbidden, null)]
        [TestCase(TheRefusal.TheTrackerRefuses, HttpStatusCode.BadRequest, "additional-fields-not-accepted")]
        [TestCase(TheRefusal.TheFieldIsInUse, HttpStatusCode.Conflict, "additional-field-in-use")]
        [TestCase(TheRefusal.NoSuchConnection, HttpStatusCode.NotFound, null)]
        public async Task Each_refusal_of_a_save_has_its_status_and_the_two_the_tab_words_itself_their_code(TheRefusal refusal, HttpStatusCode status, string? code)
        {
            var route = $"{Connections}/{connectionId}/additional-fields";
            var save = SaveOf(await ReadTheFields(route));
            var fields = save["fields"]!.AsArray();
            fields.Add(new JsonObject { ["id"] = -1, ["displayName"] = "Fix Versions", ["reference"] = "fixVersionz", ["isPredefined"] = false });
            switch (refusal)
            {
                case TheRefusal.SomeoneElseSavedFirst:
                    save["concurrencyToken"] = Guid.NewGuid().ToString();
                    break;
                case TheRefusal.TooManyFieldsForTheLicence:
                    premium = false;
                    break;
                case TheRefusal.TheTrackerRefuses:
                    trackerRefusal = "Jira knows no field 'fixVersionz'.";
                    break;
                case TheRefusal.TheFieldIsInUse:
                    await WriteBackInto("Caused by");
                    save = SaveOf(await ReadTheFields(route));
                    save["fields"] = new JsonArray();
                    break;
                case TheRefusal.NoSuchConnection:
                    route = $"{Connections}/987654/additional-fields";
                    break;
            }

            using var response = await Client.AsSystemAdmin().PutAsync(route, JsonContent.Create(save));
            var body = await response.Content.ReadAsStringAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(status), $"WHAT: it answered {(int)response.StatusCode} {body}. WHY: a caller tells the refusals apart. HOW: answer {(int)status}.");
            if (code is not null)
            {
                var problem = JsonNode.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body)!;
                Assert.That(problem["code"]?.GetValue<string>(), Is.EqualTo(code), $"WHAT: the refusal reads {body}. WHY: the tab shows the server's sentence for this one. HOW: set code {code}.");
                Assert.That(problem["detail"]?.GetValue<string>(), Does.Contain(refusal == TheRefusal.TheTrackerRefuses ? "fixVersionz" : "Caused by"), $"WHAT: the refusal reads {body}. WHY: the admin must learn what to change. HOW: say it in detail.");
            }

            Assert.That(StoredFields(), Is.EquivalentTo(AsSeeded), "WHAT: the refused save changed the fields. WHY: a refused save writes nothing. HOW: decide before storing.");
        }

        [TestCase("GET")]
        [TestCase("PUT")]
        public async Task A_signed_in_user_who_is_no_admin_can_neither_read_nor_save_the_fields(string method)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), $"{Connections}/{connectionId}/additional-fields");
            if (method == "PUT")
            {
                request.Content = JsonContent.Create(new { fields = Array.Empty<object>(), concurrencyToken = Guid.NewGuid(), startUpdates = false });
            }

            using var response = await Client.AsViewer().SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a viewer's {method} answered {(int)response.StatusCode}. WHY: connections are a System Admin's. HOW: guard it like the connection routes.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task A_connection_save_that_sends_no_field_list_leaves_every_field_as_stored(bool sentAsNull)
        {
            var connection = await ReadTheConnection();
            connection.Remove(Fields);
            if (sentAsNull)
            {
                connection[Fields] = null;
            }

            using var response = await SaveTheConnection(connection);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the connection save answered {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}. WHY: the connection page sends no fields. HOW: read an absent list as leave them.");
            Assert.That(StoredFields(), Is.EquivalentTo(AsSeeded), "WHAT: saving the connection removed fields. WHY: they are edited on Connection mapping. HOW: merge only a list that was sent.");
        }

        [Test]
        public async Task A_connection_save_that_sends_an_empty_field_list_still_removes_the_admin_s_own_fields()
        {
            var connection = await ReadTheConnection();
            connection[Fields] = new JsonArray();

            using var response = await SaveTheConnection(connection);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: an older client's save was refused. WHY: it may still send the list for one release. HOW: merge it as before.");
            Assert.That(StoredFields(), Is.EqualTo(OnlyTheTrackers), "WHAT: an empty list did not remove the fields. WHY: present and empty means none. HOW: tell it apart from absent.");
        }

        [Test]
        public async Task A_connection_save_that_sends_a_field_list_still_adds_and_renames()
        {
            var connection = await ReadTheConnection();
            var fields = connection[Fields]!.AsArray();
            fields.Single(field => field!["displayName"]!.GetValue<string>() == "Story Points")!["displayName"] = "Estimate";
            fields.Add(new JsonObject { ["id"] = -1, ["displayName"] = "Fix Versions", ["reference"] = "fixVersions", ["isPredefined"] = false });

            using var response = await SaveTheConnection(connection);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: an older client's save was refused. WHY: it may still send the list for one release. HOW: merge it as before.");
            Assert.That(StoredFields(), Is.EquivalentTo(RenamedAndAdded), "WHAT: the sent list was not merged. WHY: older clients edit fields this way. HOW: hand a present list to the merge.");
        }

        [Test]
        public async Task A_connection_save_that_removes_a_field_together_with_the_mapping_writing_to_it_is_accepted()
        {
            await WriteBackInto("Caused by");
            var connection = await ReadTheConnection();
            connection[Fields] = new JsonArray([.. connection[Fields]!.AsArray().Where(field => field!["displayName"]!.GetValue<string>() != "Caused by").Select(field => field!.DeepClone())]);
            connection["writeBackMappingDefinitions"] = new JsonArray();

            using var response = await SaveTheConnection(connection);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: it answered {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}. WHY: nothing uses the field once this save is stored. HOW: judge the mappings the save leaves.");
        }

        [TestCase("")]
        [TestCase("/validate")]
        public async Task Creating_or_checking_a_connection_reads_a_null_field_list_as_none(string action)
        {
            var connection = await ReadTheConnection();
            connection["id"] = 0;
            connection["name"] = "Jira new";
            connection[Fields] = null;

            using var content = new StringContent(connection.ToJsonString(), Encoding.UTF8, "application/json");
            using var response = await Client.AsSystemAdmin().PostAsync(new Uri($"{Connections}{action}", UriKind.Relative), content);

            Assert.That(response.IsSuccessStatusCode, Is.True, $"WHAT: it answered {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}. WHY: a connection with no fields is ordinary. HOW: read null as empty.");
        }

        private static JsonObject SaveOf(JsonObject read) => new()
        {
            ["fields"] = read["fields"]!.DeepClone(),
            ["concurrencyToken"] = read["concurrencyToken"]!.DeepClone(),
            ["startUpdates"] = false,
        };

        private async Task<JsonObject> ReadTheFields(string route)
        {
            using var response = await Client.AsSystemAdmin().GetAsync(route);
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: reading the fields answered {(int)response.StatusCode} {body}. WHY: every change starts from this read. HOW: serve {route}.");
            return JsonNode.Parse(body)!.AsObject();
        }

        private async Task<JsonObject> ReadTheConnection()
        {
            var body = await Client.AsSystemAdmin().GetStringAsync(new Uri($"{Connections}/{connectionId}", UriKind.Relative));
            return JsonNode.Parse(body)!.AsObject();
        }

        private async Task<HttpResponseMessage> SaveTheConnection(JsonObject connection)
        {
            using var content = new StringContent(connection.ToJsonString(), Encoding.UTF8, "application/json");
            return await Client.AsSystemAdmin().PutAsync(new Uri($"{Connections}/{connectionId}", UriKind.Relative), content);
        }

        private async Task WriteBackInto(string field)
        {
            using var scope = NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = await context.WorkTrackingSystemConnections
                .Include(candidate => candidate.AdditionalFieldDefinitions)
                .Include(candidate => candidate.WriteBackMappingDefinitions)
                .SingleAsync(candidate => candidate.Id == connectionId);
            connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
            {
                AdditionalFieldDefinitionId = connection.AdditionalFieldDefinitions.Single(candidate => candidate.DisplayName == field).Id,
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Team,
                TargetValueType = WriteBackTargetValueType.FormattedText,
                DateFormat = "yyyy-MM-dd",
            });
            await context.SaveChangesAsync();
        }

        private List<string> StoredFields()
        {
            using var scope = NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections
                .AsNoTracking()
                .Include(connection => connection.AdditionalFieldDefinitions)
                .Single(connection => connection.Id == connectionId)
                .AdditionalFieldDefinitions.Select(field => field.DisplayName)];
        }
    }
}
