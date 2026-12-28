using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Platform.Host;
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
    /// What the browser is answered while an administrator signs a connection in with OAuth and out again. The provider
    /// sends the browser back to the callback, so that route answers without a sign-in to Lighthouse and trusts only the
    /// state it handed out itself.
    /// </summary>
    public class OAuthWireContractTest : WireContractTest
    {
        private const string ProviderKey = AuthenticationMethodKeys.JiraOAuth;

        private const string CodeOfTheProvider = "code-of-the-provider";

        private const string PageOfTheProvider = "https://provider.example/authorize?client_id=lighthouse-app";

        private bool hasPremium;

        private int connectionId;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
        {
            var host = TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged).WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                var jira = new Mock<IOAuthProvider>();
                jira.SetupGet(provider => provider.ProviderKey).Returns(ProviderKey);
                jira.Setup(provider => provider.ScopesFor(It.IsAny<WorkItemRights>())).Returns([]);
                jira.Setup(provider => provider.BuildAuthorizationUrl(It.IsAny<OAuthFlowContext>())).Returns(new Uri(PageOfTheProvider));
                jira.Setup(provider => provider.ExchangeCodeAsync(CodeOfTheProvider, It.IsAny<OAuthFlowContext>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(() => new OAuthTokens("access-1", "refresh-1", Clock.GetUtcNow().AddHours(1)));
                services.RemoveAll<IOAuthProvider>();
                services.AddSingleton(jira.Object);

                // The host refuses to start when a sign-in method has no provider.
                services.AddSingleton<IOAuthProvider>(provider => new StubOAuthProvider(
                    provider.GetRequiredService<IServiceConfig>(), provider.GetRequiredService<TimeProvider>(), AuthenticationMethodKeys.AzureDevOpsOAuth));

                var licence = new Mock<ILicenseService>();
                licence.Setup(service => service.CanUsePremiumFeatures()).Returns(() => hasPremium);
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ => licence.Object);
            }));

            host.ClientOptions.AllowAutoRedirect = false;
            return host;
        }

        [SetUp]
        public async Task AConnectionNobodySignedInIsStored()
        {
            hasPremium = true;
            using var scope = NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Payments", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = ProviderKey };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = OAuthWorkTrackingOptionNames.ClientId, Value = "lighthouse-app" });
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = OAuthWorkTrackingOptionNames.ClientSecret, Value = "app-secret", IsSecret = true });
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();
            connectionId = connection.Id;
        }

        [Test]
        public async Task Starting_a_sign_in_answers_200_with_the_address_of_the_provider()
        {
            using var response = await Ask(Client.AsSystemAdmin(), "connect");

            var answer = await response.Content.ReadAsStringAsync();
            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: starting a sign-in answered {(int)response.StatusCode} {answer}. WHY: an administrator with premium may sign a connection in. HOW: answer 200.");
            Assert.That(JsonNode.Parse(answer)?["authorizationUrl"]?.GetValue<string>(), Is.EqualTo(PageOfTheProvider), $"WHAT: the answer reads {answer}. WHY: the page opens the address it reads from authorizationUrl. HOW: answer the address the provider built, under that name.");
        }

        [Test]
        public async Task Starting_a_sign_in_without_signing_in_to_Lighthouse_answers_401()
        {
            using var response = await Ask(Client.AsAnonymous(), "connect");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "WHAT: a caller nobody knows was not turned away with 401. WHY: only an administrator signs a connection in. HOW: require a sign-in on the route.");
        }

        [Test]
        public async Task Starting_a_sign_in_without_the_admin_right_answers_403()
        {
            using var response = await Ask(Client.AsViewer(), "connect");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), "WHAT: a caller without the admin right was not turned away with 403. WHY: only an administrator signs a connection in. HOW: guard the route with that right.");
        }

        [Test]
        public async Task Starting_a_sign_in_without_premium_answers_403()
        {
            hasPremium = false;

            using var response = await Ask(Client.AsSystemAdmin(), "connect");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), "WHAT: an installation without premium was not turned away with 403. WHY: signing in with OAuth is a premium feature. HOW: guard the route with the licence.");
        }

        [Test]
        public async Task Coming_back_from_the_provider_redirects_to_the_success_page_and_stores_the_sign_in()
        {
            using var response = await ComeBackFromTheProvider(StateHandedOut());

            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect), $"WHAT: the callback answered {(int)response.StatusCode}. WHY: the browser stands in a popup that has to go on to a page of Lighthouse. HOW: answer 302.");
            Assert.That(response.Headers.Location?.ToString(), Is.EqualTo($"/oauth/popup-complete?status=success&connectionId={connectionId}"), "WHAT: the callback sends the popup elsewhere. WHY: the page reads the outcome and the connection from this address. HOW: redirect to the agreed address.");
            Assert.That(await StoredStatus(), Is.EqualTo(OAuthCredentialStatus.Valid), "WHAT: no valid sign-in is stored for the connection. WHY: the page now says the connection is signed in. HOW: store the tokens before redirecting.");
        }

        [Test]
        public async Task Coming_back_with_a_changed_state_answers_400_and_stores_no_sign_in()
        {
            using var response = await ComeBackFromTheProvider(AChangedState());

            var answer = await response.Content.ReadAsStringAsync();
            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), $"WHAT: the callback answered {(int)response.StatusCode} {answer}. WHY: a state Lighthouse did not hand out comes from someone else, who could sign the connection in to an account of theirs. HOW: answer 400.");
            Assert.That(answer, Does.Contain("\"invalid state\""), $"WHAT: the refusal reads {answer}. WHY: the reason tells this refusal from a missing code. HOW: answer the agreed reason.");
            Assert.That(await StoredStatus(), Is.Null, "WHAT: a sign-in is stored. WHY: a refused callback changes nothing. HOW: check the state before asking the provider for tokens.");
        }

        [Test]
        public async Task Ending_a_sign_in_answers_204()
        {
            using var response = await Ask(Client.AsSystemAdmin(), "disconnect");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent), $"WHAT: ending a sign-in answered {(int)response.StatusCode}. WHY: there is nothing to say once it is ended. HOW: answer 204.");
        }

        private Task<HttpResponseMessage> Ask(HttpClient caller, string step) => caller.PostAsJsonAsync($"/api/oauth/{ProviderKey}/{step}", new { connectionId });

        // The provider keeps to the address it was given and adds only the code and the state.
        private Task<HttpResponseMessage> ComeBackFromTheProvider(string state)
            => Client.AsAnonymous().GetAsync(new Uri($"/api/oauth/callback?code={CodeOfTheProvider}&state={Uri.EscapeDataString(state)}", UriKind.Relative));

        private string StateHandedOut() => Services.GetRequiredService<IOAuthStateTokenIssuer>().Issue(connectionId, ProviderKey);

        // What another state says, under the signature of this one: it reads well, so only the signature gives it away.
        private string AChangedState() => $"{StateHandedOut().Split('.')[0]}.{StateHandedOut().Split('.')[1]}";

        private async Task<OAuthCredentialStatus?> StoredStatus()
        {
            using var scope = NewScope();
            var stored = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().OAuthCredentials
                .AsNoTracking()
                .SingleOrDefaultAsync(credential => credential.WorkTrackingSystemConnectionId == connectionId);
            return stored?.Status;
        }
    }
}
