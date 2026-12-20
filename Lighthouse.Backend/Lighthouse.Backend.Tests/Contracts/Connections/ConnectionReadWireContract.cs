using System.Net;
using System.Text.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Contracts.Connections
{
    /// <summary>
    /// The connection a caller reads, stored with one secret option, one plain option and one additional field, and
    /// the checks that the answer blanks the secret and carries the rest. Shared by the fixtures with sign-in on and off.
    /// </summary>
    public abstract class ConnectionReadWireContract : WireContractTest
    {
        protected const string FullListPath = "/api/v1/worktrackingsystemconnections";
        protected const string SecretValue = "encrypted-blob-here";
        protected const string NonSecretValue = "https://example.test/project";
        protected const string SecretKey = "PersonalAccessToken";
        protected const string NonSecretKey = "Url";
        protected const string AdditionalFieldName = "Story Points";
        protected const string ConnectionName = "Primary Jira";
        protected const int ConnectionIdNobodyHolds = 999999;

        private const string AdditionalFieldReference = "customfield_10016";

        protected int SeededConnectionId { get; private set; }

        protected string SeededConnectionPath => ConnectionPath(SeededConnectionId);

        protected static string ConnectionPath(int connectionId) => $"{FullListPath}/{connectionId}";

        [SetUp]
        public void StartFromOneSeededConnection()
        {
            using var scope = NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var connection = new WorkTrackingSystemConnection
            {
                Name = ConnectionName,
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = "pat",
            };
            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = NonSecretKey,
                Value = NonSecretValue,
                IsSecret = false,
                IsOptional = false,
            });
            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = SecretKey,
                Value = SecretValue,
                IsSecret = true,
                IsOptional = false,
            });

            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition
            {
                DisplayName = AdditionalFieldName,
                Reference = AdditionalFieldReference,
            });

            dbContext.WorkTrackingSystemConnections.Add(connection);
            dbContext.SaveChanges();
            SeededConnectionId = connection.Id;
        }

        protected async Task AssertFullConnectionWithSecretsBlanked(HttpResponseMessage response)
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var body = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(body);
            var connection = document.RootElement;
            var options = connection.GetProperty("options").EnumerateArray().ToList();
            var fieldNames = connection.GetProperty("additionalFieldDefinitions").EnumerateArray()
                .Select(field => field.GetProperty("displayName").GetString());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(connection.GetProperty("id").GetInt32(), Is.EqualTo(SeededConnectionId));
                Assert.That(connection.GetProperty("name").GetString(), Is.EqualTo(ConnectionName));
                Assert.That(fieldNames, Does.Contain(AdditionalFieldName));
                Assert.That(options.Single(o => o.GetProperty("key").GetString() == NonSecretKey).GetProperty("value").GetString(), Is.EqualTo(NonSecretValue));
                Assert.That(options.Single(o => o.GetProperty("key").GetString() == SecretKey).GetProperty("value").GetString(), Is.Empty);
                Assert.That(body, Does.Not.Contain(SecretValue));
            }
        }
    }
}
