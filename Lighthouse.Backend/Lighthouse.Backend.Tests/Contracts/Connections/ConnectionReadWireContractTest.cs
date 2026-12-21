using System.Net;
using System.Text.Json;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Contracts.Connections
{
    /// <summary>
    /// What each role reads of the connections on the wire: the full list and a single connection only for a System
    /// Admin, with secrets blanked; the summary for unit admins, with exactly the fields the settings form reads; and a
    /// refusal that names nothing of the connection. A single read by a non-admin also changes nothing stored.
    /// </summary>
    public class ConnectionReadWireContractTest : ConnectionReadWireContract
    {
        private const string SummaryPath = "/api/v1/worktrackingsystemconnections/summary";
        private const string PredefinedFieldName = "Flagged";
        private const string DriftedPredefinedFieldReference = "customfield_stale";
        private const int TeamScopeId = 11;
        private const int PortfolioScopeId = 22;

        private static readonly string[] FieldsOfAConnection =
        [
            "id",
            "name",
            "workTrackingSystem",
            "authenticationMethodKey",
            "authenticationMethodDisplayName",
            "availableAuthenticationMethods",
            "options",
            "additionalFieldDefinitions",
            "writeBackMappingDefinitions",
            "requiresReconnect",
            "needsWriteConsent",
            "concurrencyToken",
            "defaults",
            "supportedDefaults",
            "highestFillablePlace",
            "usedBy",
        ];

        private static readonly string[] FieldsOfAnOption = ["key", "value", "isSecret", "isOptional", "secretState"];

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged);

        [Test]
        public async Task S2_SystemAdmin_GetFullList_Returns200WithFullDtoAndSecretsBlanked()
        {
            Client.AsSystemAdmin();

            var response = await Client.GetAsync(FullListPath);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var body = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(body);

            var first = document.RootElement.EnumerateArray().First();
            Assert.That(first.TryGetProperty("options", out var options), Is.True);

            var secretOption = options.EnumerateArray()
                .Single(o => o.GetProperty("key").GetString() == SecretKey);
            var nonSecretOption = options.EnumerateArray()
                .Single(o => o.GetProperty("key").GetString() == NonSecretKey);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(secretOption.GetProperty("value").GetString(), Is.Empty);
                Assert.That(nonSecretOption.GetProperty("value").GetString(), Is.EqualTo(NonSecretValue));
            }
        }

        [Test]
        public async Task SystemAdmin_GetFullList_CarriesExactlyTheFieldsOfAConnectionAndOfItsOptions()
        {
            Client.AsSystemAdmin();

            var response = await Client.GetAsync(FullListPath);
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var connection = document.RootElement.EnumerateArray().Single(c => c.GetProperty("id").GetInt32() == SeededConnectionId);
            var plainOption = connection.GetProperty("options").EnumerateArray().Single(o => o.GetProperty("key").GetString() == NonSecretKey);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(PropertyNames(connection), Is.EquivalentTo(FieldsOfAConnection));
                Assert.That(PropertyNames(plainOption), Is.EquivalentTo(FieldsOfAnOption));
            }
        }

        [Test]
        public async Task S2_TeamAdmin_GetFullList_Returns403()
        {
            Client.AsTeamAdmin(TeamScopeId);

            var response = await Client.GetAsync(FullListPath);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task S2_PortfolioAdmin_GetFullList_Returns403()
        {
            Client.AsPortfolioAdmin(PortfolioScopeId);

            var response = await Client.GetAsync(FullListPath);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task S2_TeamAdmin_GetSummary_CarriesTheFieldsTheSettingsFormReads()
        {
            Client.AsTeamAdmin(TeamScopeId);

            var response = await Client.GetAsync(SummaryPath);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            await AssertSummaryShape(response);
        }

        [Test]
        public async Task S2_TeamAdmin_GetSummary_CarriesTheConnectionsAdditionalFieldsAndSupportedDefaults()
        {
            Client.AsTeamAdmin(TeamScopeId);

            var response = await Client.GetAsync(SummaryPath);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var summary = document.RootElement.EnumerateArray().Single();
            var field = summary.GetProperty("additionalFieldDefinitions").EnumerateArray().Single();
            var supportedDefaults = summary.GetProperty("supportedDefaults").EnumerateArray()
                .Select(d => d.GetString()).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(field.GetProperty("id").GetInt32(), Is.GreaterThan(0));
                Assert.That(field.GetProperty("displayName").GetString(), Is.EqualTo(AdditionalFieldName));
                Assert.That(supportedDefaults, Does.Contain("estimationForTeams"));
                Assert.That(supportedDefaults, Has.Count.EqualTo(SupportedConnectionDefaults.For(WorkTrackingSystems.Jira).Count));
            }
        }

        [Test]
        public async Task S2_PortfolioAdmin_GetSummary_CarriesTheFieldsTheSettingsFormReads()
        {
            Client.AsPortfolioAdmin(PortfolioScopeId);

            var response = await Client.GetAsync(SummaryPath);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            await AssertSummaryShape(response);
        }

        [Test]
        public async Task S2_Viewer_GetFullList_Returns403()
        {
            Client.AsViewer();

            var response = await Client.GetAsync(FullListPath);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task S2_Viewer_GetSummary_Returns403()
        {
            Client.AsViewer();

            var response = await Client.GetAsync(SummaryPath);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task S2_AnyCaller_ResponseBodyNeverContainsSecretValue_Regression()
        {
            var systemAdminFullList = await GetWithIdentity(c => c.AsSystemAdmin(), FullListPath);
            var teamAdminSummary = await GetWithIdentity(c => c.AsTeamAdmin(TeamScopeId), SummaryPath);
            var portfolioAdminSummary = await GetWithIdentity(c => c.AsPortfolioAdmin(PortfolioScopeId), SummaryPath);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(systemAdminFullList, Does.Not.Contain(SecretValue));
                Assert.That(teamAdminSummary, Does.Not.Contain(SecretValue));
                Assert.That(portfolioAdminSummary, Does.Not.Contain(SecretValue));
            }
        }

        [Test]
        public async Task S2_Viewer_GetSingleConnection_Returns403()
        {
            Client.AsViewer();

            var response = await Client.GetAsync(SeededConnectionPath);

            await AssertRefused(response);
        }

        [Test]
        public async Task S2_TeamAdmin_GetSingleConnection_Returns403()
        {
            Client.AsTeamAdmin(TeamScopeId);

            var response = await Client.GetAsync(SeededConnectionPath);

            await AssertRefused(response);
        }

        [Test]
        public async Task S2_PortfolioAdmin_GetSingleConnection_Returns403()
        {
            Client.AsPortfolioAdmin(PortfolioScopeId);

            var response = await Client.GetAsync(SeededConnectionPath);

            await AssertRefused(response);
        }

        [Test]
        public async Task S2_NonAdmins_GetSingleConnectionThatDoesNotExist_Returns403SoTheAnswerRevealsNoIds()
        {
            var path = ConnectionPath(ConnectionIdNobodyHolds);

            var viewer = await StatusWithIdentity(c => c.AsViewer(), path);
            var teamAdmin = await StatusWithIdentity(c => c.AsTeamAdmin(TeamScopeId), path);
            var portfolioAdmin = await StatusWithIdentity(c => c.AsPortfolioAdmin(PortfolioScopeId), path);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(viewer, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(teamAdmin, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(portfolioAdmin, Is.EqualTo(HttpStatusCode.Forbidden));
            }
        }

        [Test]
        public async Task S2_SystemAdmin_GetSingleConnection_Returns200WithSecretsBlanked()
        {
            Client.AsSystemAdmin();

            var response = await Client.GetAsync(SeededConnectionPath);

            await AssertFullConnectionWithSecretsBlanked(response);
        }

        [Test]
        public async Task S2_SystemAdmin_GetSingleConnectionThatDoesNotExist_Returns404()
        {
            Client.AsSystemAdmin();

            var response = await Client.GetAsync(ConnectionPath(ConnectionIdNobodyHolds));

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        }

        [Test]
        public async Task S2_SystemAdmin_GetSingleConnection_ServesTheResolvedReferenceOfADriftedPredefinedFieldAndStoresNothing()
        {
            await GivenThePredefinedFieldHasDrifted();
            Client.AsSystemAdmin();

            var response = await Client.GetAsync(SeededConnectionPath);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            using var served = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var servedReference = served.RootElement.GetProperty("additionalFieldDefinitions").EnumerateArray()
                .Single(field => field.GetProperty("isPredefined").GetBoolean()).GetProperty("reference").GetString();
            var predefinedFields = StoredPredefinedFields();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(servedReference, Is.Not.EqualTo(DriftedPredefinedFieldReference));
                Assert.That(predefinedFields, Has.Count.EqualTo(1));
                Assert.That(predefinedFields[0].Reference, Is.EqualTo(DriftedPredefinedFieldReference));
            }
        }

        [Test]
        public async Task S2_NonAdmins_GetSingleConnection_LeaveADriftedPredefinedFieldAsItIs()
        {
            await GivenThePredefinedFieldHasDrifted();

            await ReadTheConnectionAsEveryNonAdmin();

            var predefinedFields = StoredPredefinedFields();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(predefinedFields, Has.Count.EqualTo(1));
                Assert.That(predefinedFields[0].Reference, Is.EqualTo(DriftedPredefinedFieldReference));
            }
        }

        [Test]
        public async Task S2_NonAdmins_GetSingleConnection_RegisterNoMissingPredefinedField()
        {
            await ReadTheConnectionAsEveryNonAdmin();

            Assert.That(StoredPredefinedFields(), Is.Empty);
        }

        private async Task<string> GetWithIdentity(Func<HttpClient, HttpClient> applyIdentity, string path)
        {
            var response = await ResponseWithIdentity(applyIdentity, path);
            return await response.Content.ReadAsStringAsync();
        }

        private async Task<HttpStatusCode> StatusWithIdentity(Func<HttpClient, HttpClient> applyIdentity, string path)
        {
            var response = await ResponseWithIdentity(applyIdentity, path);
            return response.StatusCode;
        }

        private async Task<HttpResponseMessage> ResponseWithIdentity(Func<HttpClient, HttpClient> applyIdentity, string path)
        {
            applyIdentity(Client);
            return await Client.GetAsync(path);
        }

        private async Task ReadTheConnectionAsEveryNonAdmin()
        {
            await StatusWithIdentity(c => c.AsViewer(), SeededConnectionPath);
            await StatusWithIdentity(c => c.AsTeamAdmin(TeamScopeId), SeededConnectionPath);
            await StatusWithIdentity(c => c.AsPortfolioAdmin(PortfolioScopeId), SeededConnectionPath);
        }

        private static async Task AssertRefused(HttpResponseMessage response)
        {
            var body = await response.Content.ReadAsStringAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(body, Does.Not.Contain(ConnectionName));
                Assert.That(body, Does.Not.Contain(NonSecretValue));
            }
        }

        private async Task GivenThePredefinedFieldHasDrifted()
        {
            using var scope = NewScope();
            var repository = scope.ServiceProvider.GetRequiredService<IRepository<WorkTrackingSystemConnection>>();
            var connection = repository.GetById(SeededConnectionId)!;
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition
            {
                DisplayName = PredefinedFieldName,
                Reference = DriftedPredefinedFieldReference,
                IsPredefined = true,
            });
            await repository.Save();
        }

        private List<AdditionalFieldDefinition> StoredPredefinedFields()
        {
            using var scope = NewScope();
            var repository = scope.ServiceProvider.GetRequiredService<IRepository<WorkTrackingSystemConnection>>();
            return repository.GetById(SeededConnectionId)!.AdditionalFieldDefinitions
                .Where(field => field.IsPredefined)
                .ToList();
        }

        private static IEnumerable<string> PropertyNames(JsonElement element) => element.EnumerateObject().Select(property => property.Name);

        private static async Task AssertSummaryShape(HttpResponseMessage response)
        {
            var body = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(body);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(document.RootElement.ValueKind, Is.EqualTo(JsonValueKind.Array));
                Assert.That(document.RootElement.GetArrayLength(), Is.GreaterThan(0));
            }

            var allowedProperties = new HashSet<string>(StringComparer.Ordinal)
            {
                "id",
                "name",
                "workTrackingSystem",
                "additionalFieldDefinitions",
                "defaults",
                "supportedDefaults",
                "highestFillablePlace",
            };

            foreach (var item in document.RootElement.EnumerateArray())
            {
                var propertyNames = item.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);

                Assert.That(propertyNames, Is.EquivalentTo(allowedProperties));
            }
        }
    }
}
