using Lighthouse.Backend.API;
using Lighthouse.Backend.Models.OAuth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Acceptance.OAuthTokens
{
    /// <summary>
    /// What an administrator and a refresh rely on at the edges of a sign-in: ending one that was never made, a renewal
    /// that is stopped halfway, and a renewal in the customer's own directory.
    /// </summary>
    [TestFixture]
    public sealed class RenewingAndEndingASignInTest
    {
        private OAuthConnectionScenario scenario = null!;

        [SetUp]
        public void Compose() => scenario = new OAuthConnectionScenario();

        [TearDown]
        public void Dispose() => scenario.Dispose();

        [Test]
        public async Task Disconnecting_a_connection_that_was_never_signed_in_ends_without_an_error()
        {
            using var scope = scenario.NewScope();
            var controller = ActivatorUtilities.CreateInstance<OAuthController>(scope.ServiceProvider);

            var answer = await controller.Disconnect(scenario.Provider.ProviderKey, new OAuthDisconnectRequest(scenario.ConnectionId), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<NoContentResult>(),
                    "Expected the usual answer. Why it matters: the connection is signed out, which is what was asked for. How to fix: end quietly when no sign-in is stored.");
                Assert.That(await scenario.StoredSignIn(), Is.Null,
                    "Expected no sign-in to be stored. Why it matters: a connection nobody signed in must not look like one that was signed out. How to fix: store nothing when there is nothing to end.");
            }
        }

        [Test]
        public async Task A_renewal_that_is_stopped_keeps_the_sign_in_and_the_next_request_renews_it()
        {
            await scenario.GivenASignInWhoseTokenHasExpired();
            scenario.Provider.HoldTheNextRenewal();
            using var stop = new CancellationTokenSource();
            using var stoppedScope = scenario.NewScope();
            var stopped = scenario.TokenSentBy(OAuthConnectionScenario.NewSignInFor(stoppedScope), stoppedScope, stop.Token);
            await scenario.Provider.TheHeldRenewalHasStarted();

            await stop.CancelAsync();

            Assert.That(async () => await stopped.WaitAsync(OAuthConnectionScenario.LongestWait), Throws.InstanceOf<OperationCanceledException>(),
                "Expected the stop to come back as a stop. Why it matters: any other error tells the administrator to sign in again. How to fix: pass a cancelled renewal on as it is.");
            Assert.That((await scenario.StoredSignIn())?.Status, Is.EqualTo(OAuthCredentialStatus.Valid),
                "Expected the sign-in to stay valid. Why it matters: the provider refused nothing, so nobody has to sign in again. How to fix: record a failed renewal only when the provider failed.");

            using var nextScope = scenario.NewScope();
            Assert.That(await scenario.TokenSentBy(OAuthConnectionScenario.NewSignInFor(nextScope), nextScope), Is.EqualTo("access-2"),
                "Expected the next request to renew the token. Why it matters: a stop must cost one request, not the connection. How to fix: leave the stored sign-in as it was.");
        }

        [Test]
        public async Task A_renewal_asks_the_directory_the_connection_belongs_to()
        {
            await scenario.GivenASignInWhoseTokenHasExpired();
            using var scope = scenario.NewScope();

            await scenario.TokenSentBy(OAuthConnectionScenario.NewSignInFor(scope), scope);

            Assert.That(scenario.Provider.Renewals.Select(renewal => renewal.TenantId), Is.EqualTo(new[] { OAuthConnectionScenario.Tenant }),
                "Expected the renewal to name the directory of the connection. Why it matters: another directory does not know the sign-in and refuses it. How to fix: hand the directory of the connection to the provider.");
        }
    }
}
