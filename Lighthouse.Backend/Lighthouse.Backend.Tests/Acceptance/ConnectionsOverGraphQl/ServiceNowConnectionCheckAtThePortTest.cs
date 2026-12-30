using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.TrackerIntegration;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl
{
    /// <summary>
    /// An instance that is not there, asked by the product's own connector. The address is a closed port of this machine, so
    /// nothing outside it is needed and the answer is always the same.
    /// </summary>
    [TestFixture]
    public class ServiceNowConnectionCheckAtThePortTest : ConnectionsAtThePortTest
    {
        private const int Stored = 7;

        private const string NotThere = "http://127.0.0.1:1/";

        private const string Check =
            $$"""mutation { checkConnection(connection: { tracker: SERVICE_NOW, signInMethod: "{{AuthenticationMethodKeys.ServiceNowBasic}}", options: [{ key: "{{ServiceNowWorkTrackingOptionNames.InstanceUrl}}", value: "{{NotThere}}", isSecret: false, isOptional: false }, { key: "{{ServiceNowWorkTrackingOptionNames.Username}}", value: "reader", isSecret: false, isOptional: false }, { key: "{{ServiceNowWorkTrackingOptionNames.Password}}", value: "made-up", isSecret: true, isOptional: false }] }) { code message } }""";

        [SetUp]
        public Task GivenTheRealConnectors()
            => GivenAccessRulesAreOn(services =>
            {
                services.AddHttpClient();
                services.AddTrackerIntegration(new ConfigurationBuilder().Build());
                services.AddOrganisationSetup();
            });

        [Test]
        public async Task A_check_says_that_the_instance_cannot_be_reached()
        {
            var answer = await WhenAsked(Alex, Check);

            var verdict = JsonNode.Parse(answer)?["data"]?["checkConnection"];
            using var _ = Assert.EnterMultipleScope();
            Assert.That(verdict?["code"]?.GetValue<string>(), Is.EqualTo("connection_failed"), answer);
            Assert.That(verdict?["message"]?.GetValue<string>(), Is.Not.Null.And.Not.Empty);
        }

        [TestCase(null)]
        [TestCase("any-board")]
        public async Task Its_boards_or_one_of_them_are_refused_with_the_reason_and_never_answered_empty(string? board)
        {
            await GivenConnections(AConnection(
                Stored, "Service desk", WorkTrackingSystems.ServiceNow, AuthenticationMethodKeys.ServiceNowBasic,
                Plain(ServiceNowWorkTrackingOptionNames.InstanceUrl, NotThere), Plain(ServiceNowWorkTrackingOptionNames.Username, "reader"), Secret(ServiceNowWorkTrackingOptionNames.Password, "made-up")));

            var answer = await WhenTheWizardAsksFor(board);

            Assert.That(answer.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
            var verdict = answer.Value as ConnectionValidationResult;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(verdict?.IsValid, Is.False);
            Assert.That(verdict?.Message, Is.Not.Null.And.Not.Empty);
        }

        private async Task<ObjectResult> WhenTheWizardAsksFor(string? board)
        {
            using var scope = TheHarness.NewScope();
            var wizard = ActivatorUtilities.CreateInstance<WizardsController>(
                scope.ServiceProvider, Mock.Of<IJiraWorkTrackingConnector>(), Mock.Of<IAzureDevOpsWorkTrackingConnector>(), Mock.Of<ILinearWorkTrackingConnector>());
            return (ObjectResult)(board is null ? (await wizard.GetBoards(Stored)).Result! : (await wizard.GetBoardInformation(Stored, board)).Result!);
        }
    }
}
