using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts.Connections
{
    /// <summary>
    /// What a caller that saves or checks a connection over HTTP is answered when the address changed and the secret
    /// did not come with it, and what the same routes answer for the edits around it.
    /// </summary>
    public class ConnectionAddressChangeWireContractTest : WireContractTest
    {
        private const string Connections = "/api/latest/worktrackingsystemconnections";

        private const string StoredAddress = "https://payments.atlassian.net";

        private const string NewAddress = "https://billing.atlassian.net";

        private readonly List<string> addressesAsked = [];

        private int connectionId;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged).WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                var connector = new Mock<IWorkTrackingConnector>();
                connector.Setup(tracker => tracker.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
                connector.Setup(tracker => tracker.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                    .Callback<WorkTrackingSystemConnection>(connection => addressesAsked.Add(AddressOf(connection)))
                    .ReturnsAsync(ConnectionValidationResult.Success());
                services.RemoveAll<IWorkTrackingConnectorFactory>();
                services.AddSingleton(Mock.Of<IWorkTrackingConnectorFactory>(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()) == connector.Object));
            }));

        [SetUp]
        public async Task AJiraConnectionIsStoredWithItsToken()
        {
            addressesAsked.Clear();
            using var scope = NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Payments", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = AuthenticationMethodKeys.JiraCloud };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = JiraWorkTrackingOptionNames.Url, Value = StoredAddress });
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = JiraWorkTrackingOptionNames.ApiToken, Value = "token-for-payments", IsSecret = true });
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();
            connectionId = connection.Id;
        }

        [TestCase(TestName = "Saving a changed address without the secret answers 400 with \"Enter the secret again to save this connection.\"")]
        public async Task A_save_with_a_changed_address_and_no_secret_is_refused()
        {
            var body = await ReadTheConnection();
            SetTheAddress(body, NewAddress);

            var (status, answer) = await Save(body);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(status, Is.EqualTo(HttpStatusCode.BadRequest), $"WHAT: the save answered {(int)status} {answer}. WHY: a changed address needs the secret again. HOW: answer 400.");
            Assert.That(answer["code"]?.GetValue<string>(), Is.EqualTo("secret-required-for-address-change"), $"WHAT: the refusal reads {answer}. WHY: a client tells refusals apart by their code. HOW: answer the agreed code.");
            Assert.That(answer["detail"]?.GetValue<string>(), Is.EqualTo("Enter the secret again to save this connection."), $"WHAT: the refusal reads {answer}. WHY: a client of any version shows this text. HOW: answer the agreed text.");
            Assert.That(Stored().Address, Is.EqualTo(StoredAddress), "WHAT: the refused save moved the connection. WHY: a refused save writes nothing. HOW: refuse before storing.");
        }

        [TestCase(TestName = "Checking a changed address without the secret answers 400 with \"The address changed. Enter the API Token again.\" and asks no tracker")]
        public async Task A_check_of_a_changed_address_and_no_secret_is_refused()
        {
            var body = await ReadTheConnection();
            SetTheAddress(body, NewAddress);

            var (status, answer) = await Send(HttpMethod.Post, $"{Connections}/validate", body);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(status, Is.EqualTo(HttpStatusCode.BadRequest), $"WHAT: the check answered {(int)status} {answer}. WHY: a changed address needs the secret again. HOW: answer 400.");
            Assert.That(answer["isValid"]?.GetValue<bool>(), Is.False, $"WHAT: the check answered {answer}. WHY: the page reads isValid. HOW: answer it false.");
            Assert.That(answer["code"]?.GetValue<string>(), Is.EqualTo("secret_required"), $"WHAT: the check answered {answer}. WHY: a client tells refusals apart by their code. HOW: answer the agreed code.");
            Assert.That(answer["message"]?.GetValue<string>(), Is.EqualTo("The address changed. Enter the API Token again."), $"WHAT: the check answered {answer}. WHY: a client of any version shows this text. HOW: answer the agreed text.");
            Assert.That(answer["fieldName"]?.GetValue<string>(), Is.EqualTo(JiraWorkTrackingOptionNames.ApiToken), $"WHAT: the check answered {answer}. WHY: the page points at the field to fill. HOW: name the missing secret.");
            Assert.That(addressesAsked, Is.Empty, "WHAT: the tracker was asked. WHY: nothing leaves Lighthouse before the secret was entered again. HOW: refuse first.");
        }

        [Test]
        public async Task A_save_that_leaves_the_options_out_is_refused_and_keeps_the_address()
        {
            var body = await ReadTheConnection();
            body.Remove("options");

            var (status, answer) = await Save(body);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(status, Is.EqualTo(HttpStatusCode.BadRequest), $"WHAT: the save answered {(int)status}. WHY: options left out say nothing about the address and may not remove it. HOW: refuse them when the stored connection has an address.");
            Assert.That(answer["code"], Is.Null, $"WHAT: the refusal reads {answer}. WHY: no address was sent, so asking for the secret would mislead. HOW: refuse the missing options before judging the address.");
            Assert.That(Stored().Address, Is.EqualTo(StoredAddress), "WHAT: the address was removed. WHY: a refused save writes nothing. HOW: refuse the body first.");
        }

        [Test]
        public async Task A_new_name_saved_as_read_is_accepted_and_the_answer_leaves_out_who_uses_the_connection()
        {
            var body = await ReadTheConnection();
            body["name"] = "Payments live";
            body["usedBy"] = new JsonObject { ["teams"] = 99, ["portfolios"] = 99 };

            var (status, answer) = await Save(body);
            var readAgain = await ReadTheConnection();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the save answered {(int)status} {answer}. WHY: the address was sent back as read and secrets are read blank. HOW: ask for no secret.");
            Assert.That(Stored().Name, Is.EqualTo("Payments live"), "WHAT: the name was not stored. WHY: that is the save. HOW: store it.");
            Assert.That((answer.ContainsKey("usedBy"), readAgain.ContainsKey("usedBy")), Is.EqualTo((false, false)), "WHAT: a single connection says who uses it. WHY: only the list counts that, and a sent count must not come back as if it were true. HOW: leave it out.");
        }

        [Test]
        public async Task Of_two_saves_made_from_the_same_copy_the_later_one_answers_409_and_the_first_one_stays()
        {
            var first = await ReadTheConnection();
            var second = first.DeepClone().AsObject();
            first["name"] = "Named first";
            second["name"] = "Named second";
            await Save(first);

            var (status, answer) = await Save(second);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(status, Is.EqualTo(HttpStatusCode.Conflict), $"WHAT: the later save answered {(int)status} {answer}. WHY: it was made from a copy someone else changed. HOW: answer 409.");
            Assert.That(answer["code"]?.GetValue<string>(), Is.EqualTo("concurrency-conflict"), $"WHAT: the refusal reads {answer}. WHY: the page offers to reload by this code. HOW: answer the code of every other conflict.");
            Assert.That(Stored().Name, Is.EqualTo("Named first"), "WHAT: the later save replaced the first. WHY: nobody's edit is lost silently. HOW: refuse it.");
        }

        private static string AddressOf(WorkTrackingSystemConnection connection)
            => connection.Options.SingleOrDefault(option => option.Key == JiraWorkTrackingOptionNames.Url)?.Value ?? "none";

        private static void SetTheAddress(JsonObject connection, string address)
            => connection["options"]!.AsArray().Single(option => option!["key"]!.GetValue<string>() == JiraWorkTrackingOptionNames.Url)!["value"] = address;

        private async Task<JsonObject> ReadTheConnection()
            => JsonNode.Parse(await Client.AsSystemAdmin().GetStringAsync(new Uri($"{Connections}/{connectionId}", UriKind.Relative)))!.AsObject();

        private Task<(HttpStatusCode Status, JsonObject Answer)> Save(JsonObject connection) => Send(HttpMethod.Put, $"{Connections}/{connectionId}", connection);

        private async Task<(HttpStatusCode Status, JsonObject Answer)> Send(HttpMethod method, string route, JsonObject connection)
        {
            using var request = new HttpRequestMessage(method, route) { Content = new StringContent(connection.ToJsonString(), Encoding.UTF8, "application/json") };
            using var response = await Client.AsSystemAdmin().SendAsync(request);
            return (response.StatusCode, JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject());
        }

        private (string Name, string Address) Stored()
        {
            using var scope = NewScope();
            var connection = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections
                .AsNoTracking()
                .Include(candidate => candidate.Options)
                .Single(candidate => candidate.Id == connectionId);
            return (connection.Name, AddressOf(connection));
        }
    }
}
