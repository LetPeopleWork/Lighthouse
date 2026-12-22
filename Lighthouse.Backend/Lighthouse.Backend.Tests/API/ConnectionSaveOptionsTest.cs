using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text.Json;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class ConnectionSaveOptionsTest
    {
        private const int ConnectionId = 12;

        private static readonly string[] TheAddressAndTheSecret = ["Jira Url", "Api Token"];

        private WorkTrackingSystemConnection stored = null!;

        [SetUp]
        public void AStoredJiraConnection()
        {
            stored = new WorkTrackingSystemConnection
            {
                Id = ConnectionId,
                Name = "Payments",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = AuthenticationMethodKeys.JiraCloud,
            };
            stored.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Jira Url", Value = "https://payments.example.org" });
            stored.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Username", Value = "someone" });
            stored.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Api Token", Value = "the-stored-secret", IsSecret = true });
        }

        [Test]
        public async Task A_plain_option_missing_from_the_sent_list_is_removed_and_the_others_stay()
        {
            var result = await Save("""[{"key":"Jira Url","value":"https://payments.example.org"}]""");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                Assert.That(stored.Options.Select(option => option.Key), Is.EquivalentTo(TheAddressAndTheSecret),
                    "Only the plain option that was not sent may go: the address was sent, and a secret is never read, so a caller cannot send it back.");
            }
        }

        [Test]
        public async Task A_save_without_the_options_is_told_which_field_is_missing_and_what_to_send()
        {
            var result = await Save(options: null);

            var problem = result.Result.TheProblem() as ValidationProblemDetails;
            Assert.That(problem?.Errors["options"].Single(), Is.EqualTo("This save leaves out the options, which hold the connection's address. Send them as they were read."));
        }

        [Test]
        public async Task A_save_that_needs_the_secret_again_says_that_the_address_changed()
        {
            var result = await Save("""[{"key":"Jira Url","value":"https://other.example.org"},{"key":"Api Token","value":"","isSecret":true}]""");

            Assert.That(result.Result.TheProblem()?.Title, Is.EqualTo("The address of this connection changed."));
        }

        private Task<ActionResult<WorkTrackingSystemConnectionDto>> Save(string? options)
        {
            var sentOptions = options is null ? string.Empty : $",\"options\":{options}";
            var sent = JsonSerializer.Deserialize<WorkTrackingSystemConnectionDto>(
                $$"""{"id":{{ConnectionId}},"name":"Payments","workTrackingSystem":{{(int)WorkTrackingSystems.Jira}},"authenticationMethodKey":"{{AuthenticationMethodKeys.JiraCloud}}"{{sentOptions}}}""",
                JsonSerializerOptions.Web)!;
            return TheController().UpdateWorkTrackingSystemConnectionAsync(ConnectionId, sent);
        }

        private WorkTrackingSystemConnectionController TheController()
        {
            var reader = new Mock<IConnectionReader>();
            reader.Setup(connections => connections.Find(ConnectionId)).Returns(stored);
            var store = Mock.Of<IConnectionStore>();
            var structure = Mock.Of<IOrganisationStructureQuery>();
            var units = new UnitReader(UnitRepositoryDoubles.Teams().Object, UnitRepositoryDoubles.Portfolios().Object, structure);

            var connector = new Mock<IWorkTrackingConnector>();
            connector.Setup(tracker => tracker.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            var connectors = new Mock<IWorkTrackingConnectorFactory>();
            connectors.Setup(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(connector.Object);

            var additionalFields = new AdditionalFieldsInASave(
                new PredefinedAdditionalFields(connectors.Object), new DefaultsNamingFields(Mock.Of<ITerminologyService>(), structure), units);
            var saves = new ConnectionSaveService(
                reader.Object, store, new ConnectionCredentials(Mock.Of<ICryptoService>()), additionalFields, units,
                Mock.Of<IDomainEventDispatcher>(), Mock.Of<ILogger<ConnectionSaveService>>());

            return new WorkTrackingSystemConnectionController(
                reader.Object, store, new ConnectionInUsePolicy(units), Mock.Of<ILicenseService>(), connectors.Object, saves)
                .AnsweringWithProblemDetails();
        }
    }
}
