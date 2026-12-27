using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Acceptance.OAuthTokens
{
    /// <summary>
    /// A further provider is added by registering it: signing in finds it by the method the connection names, and nothing
    /// else has to know it.
    /// </summary>
    [TestFixture]
    public sealed class SigningInAtThePortTest
    {
        private OAuthConnectionScenario scenario = null!;

        [SetUp]
        public void AddOneMoreProvider() => scenario = new OAuthConnectionScenario(services => services.AddSingleton<IOAuthProvider, StubOAuthProvider>());

        [TearDown]
        public void Dispose() => scenario.Dispose();

        [Test]
        public async Task A_connection_signs_in_with_a_provider_that_was_only_registered()
        {
            var connectionId = await GivenAConnectionThatUses(AuthenticationMethodKeys.StubOAuth);
            using var scope = scenario.NewScope();
            var signIn = scope.ServiceProvider.GetRequiredService<IOAuthSignIn>();

            var address = await signIn.InitiateAsync(connectionId, CancellationToken.None);
            var sentAlong = QueryHelpers.ParseQuery(address.Query);
            await signIn.CompleteAsync(sentAlong["code"].ToString(), sentAlong["state"].ToString(), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(address.GetLeftPart(UriPartial.Path), Is.EqualTo("https://lighthouse.example/api/oauth/callback"),
                    "Expected the address the added provider builds. Why it matters: any other address belongs to a provider the connection does not use. How to fix: find the provider by the method the connection names.");
                Assert.That(await StatusOfTheSignInOf(connectionId), Is.EqualTo(OAuthCredentialStatus.Valid),
                    "Expected the connection to be signed in. Why it matters: a provider that can start a sign-in but not finish it is of no use. How to fix: complete with the provider the connection names.");
            }
        }

        private async Task<int> GivenAConnectionThatUses(string signInMethod)
        {
            using var scope = scenario.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Billing", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = signInMethod };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = OAuthWorkTrackingOptionNames.ClientId, Value = "lighthouse-app" });
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = OAuthWorkTrackingOptionNames.ClientSecret, Value = "app-secret", IsSecret = true });
            context.Add(connection);
            await context.SaveChangesAsync();
            return connection.Id;
        }

        private async Task<OAuthCredentialStatus?> StatusOfTheSignInOf(int connectionId)
        {
            using var scope = scenario.NewScope();
            var stored = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().OAuthCredentials
                .AsNoTracking()
                .SingleOrDefaultAsync(credential => credential.WorkTrackingSystemConnectionId == connectionId);
            return stored?.Status;
        }
    }
}
