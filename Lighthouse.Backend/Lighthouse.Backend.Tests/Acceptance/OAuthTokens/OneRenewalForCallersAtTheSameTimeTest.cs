using System.Collections.Concurrent;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Auth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using NUnit.Framework;
using RenewedTokens = Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth.OAuthTokens;

namespace Lighthouse.Backend.Tests.Acceptance.OAuthTokens
{
    /// <summary>
    /// A provider that replaces the refresh token at each renewal signs the connection out when the old one is used
    /// a second time. So callers that need a new token at the same time share one renewal.
    /// </summary>
    [TestFixture]
    public sealed class OneRenewalForCallersAtTheSameTimeTest
    {
        private OAuthConnectionScenario scenario = null!;

        [TearDown]
        public void Dispose() => scenario.Dispose();

        [Test]
        public async Task Two_requests_that_need_a_new_token_at_the_same_time_share_one_renewal()
        {
            // The wait is set here, so that this row speaks only about sharing. The row below leaves it at its default.
            scenario = new OAuthConnectionScenario(services => services.AddSingleton(new OAuthRefreshOptions(OAuthConnectionScenario.LongestWait)));
            await scenario.GivenASignInWhoseTokenHasExpired();
            scenario.Provider.HoldTheNextRenewal();
            using var scope = scenario.NewScope();

            var first = scenario.TokenSentBy(OAuthConnectionScenario.NewSignInFor(scope), scope);
            await scenario.Provider.TheHeldRenewalHasStarted();
            var second = scenario.TokenSentBy(OAuthConnectionScenario.NewSignInFor(scope), scope);
            scenario.Provider.FinishTheHeldRenewal();
            var tokensSent = await Task.WhenAll(first, second).WaitAsync(OAuthConnectionScenario.LongestWait);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(scenario.Provider.Renewals, Has.Count.EqualTo(1),
                    "Expected one renewal for both requests. Why it matters: the second would use a refresh token that is already spent, and the provider signs the connection out. How to fix: let everything in one scope share the lock around the renewal.");
                Assert.That(tokensSent, Has.All.EqualTo("access-1"),
                    "Expected both requests to carry the token of that one renewal. Why it matters: any other token is refused by the tracker. How to fix: read the stored token again after the wait.");
            }
        }

        [Test]
        public async Task A_request_waits_for_a_running_renewal_when_nobody_configured_how_long()
        {
            scenario = new OAuthConnectionScenario();
            await scenario.GivenASignInWhoseTokenHasExpired();
            scenario.Provider.HoldTheNextRenewal();
            using var scope = scenario.NewScope();
            var signIn = OAuthConnectionScenario.NewSignInFor(scope);

            var renewing = scenario.TokenSentBy(signIn, scope);
            await scenario.Provider.TheHeldRenewalHasStarted();
            var waiting = scenario.TokenSentBy(signIn, scope);
            var refusedAtOnce = waiting.IsCompleted;
            scenario.Provider.FinishTheHeldRenewal();
            await renewing.WaitAsync(OAuthConnectionScenario.LongestWait);

            Assert.That(refusedAtOnce, Is.False,
                "Expected the second request to wait for the running renewal. Why it matters: a refused request fails a refresh that a short wait would have saved. How to fix: use the default wait when none is registered.");
            var tokenSent = await waiting.WaitAsync(OAuthConnectionScenario.LongestWait);
            Assert.That(tokenSent, Is.EqualTo("access-1"),
                "Expected the request that waited to carry the renewed token. Why it matters: the wait is only worth it when the token comes out of it. How to fix: read the stored token again after the wait.");
        }
    }

    /// <summary>
    /// One Azure DevOps connection signed in with OAuth, over a database of its own, with everything else registered as
    /// the application registers it. Only the identity provider is replaced.
    /// </summary>
    internal sealed class OAuthConnectionScenario : IDisposable
    {
        public const string Tenant = "directory-of-the-customer";

        public static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(20);

        private readonly FakeTimeProvider time = new(TestToday.FrozenNow);

        private readonly ServicePortHarness harness;

        public OAuthConnectionScenario(Action<IServiceCollection>? alsoRegister = null)
        {
            Provider = new RenewingProvider(time);
            harness = new ServicePortHarness(services =>
            {
                services.AddTrackerIntegration(new ConfigurationBuilder().Build());
                services.RemoveAll<IOAuthProvider>();
                services.AddSingleton<IOAuthProvider>(Provider);
                services.AddSingleton<TimeProvider>(time);
                services.AddHttpContextAccessor();
                services.AddSingleton(Mock.Of<IServiceConfig>(config =>
                    config.BaseUrl == "https://lighthouse.example" && config.OAuthStateSecret == "a-state-secret-only-this-scenario-knows"));
                alsoRegister?.Invoke(services);
            });
            ConnectionId = StoreTheConnection();
        }

        public RenewingProvider Provider { get; }

        public int ConnectionId { get; }

        // Resolving it from the scope would hand out one shared object, and with it one shared lock, whatever the
        // lifetime of what is behind it.
        public static OAuthBearerAuthStrategy NewSignInFor(IServiceScope scope)
            => ActivatorUtilities.CreateInstance<OAuthBearerAuthStrategy>(scope.ServiceProvider);

        public IServiceScope NewScope() => harness.NewScope();

        public async Task GivenASignInWhoseTokenHasExpired()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Add(new OAuthCredential
            {
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = "access-0",
                RefreshToken = "refresh-0",
                ExpiresAt = time.GetUtcNow().AddMinutes(-1),
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = time.GetUtcNow().AddHours(-1),
            });
            await context.SaveChangesAsync();
        }

        public async Task<string?> TokenSentBy(OAuthBearerAuthStrategy signIn, IServiceScope scope, CancellationToken cancellationToken = default)
        {
            var connection = scope.ServiceProvider.GetRequiredService<IConnectionReader>().Find(ConnectionId)!;
            using var request = new HttpRequestMessage(HttpMethod.Get, "https://tracker.example/items");

            await signIn.ApplyAsync(request, connection, cancellationToken);

            return request.Headers.Authorization?.Parameter;
        }

        public async Task<OAuthCredential?> StoredSignIn()
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().OAuthCredentials
                .AsNoTracking()
                .SingleOrDefaultAsync(credential => credential.WorkTrackingSystemConnectionId == ConnectionId);
        }

        public void Dispose()
        {
            Provider.FinishTheHeldRenewal();
            harness.Dispose();
        }

        private int StoreTheConnection()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection
            {
                Name = "Payments",
                WorkTrackingSystem = WorkTrackingSystems.AzureDevOps,
                AuthenticationMethodKey = AuthenticationMethodKeys.AzureDevOpsOAuth,
            };
            connection.Options.AddRange(
            [
                new WorkTrackingSystemConnectionOption { Key = OAuthWorkTrackingOptionNames.ClientId, Value = "lighthouse-app" },
                new WorkTrackingSystemConnectionOption { Key = OAuthWorkTrackingOptionNames.ClientSecret, Value = "app-secret", IsSecret = true },
                new WorkTrackingSystemConnectionOption { Key = OAuthWorkTrackingOptionNames.TenantId, Value = Tenant },
            ]);
            context.Add(connection);
            context.SaveChanges();

            return connection.Id;
        }
    }

    /// <summary>
    /// Hands out access-1, access-2 and so on, one per renewal. A renewal that is held stays open until the test
    /// finishes it or its caller gives up; a later one is answered at once, so two of them never save together.
    /// </summary>
    internal sealed class RenewingProvider(TimeProvider time) : IOAuthProvider
    {
        private readonly ConcurrentQueue<OAuthRefreshContext> renewals = new();

        private readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly TaskCompletionSource finish = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private int renewalsToHold;

        public string ProviderKey => AuthenticationMethodKeys.AzureDevOpsOAuth;

        public IReadOnlyList<OAuthRefreshContext> Renewals => [.. renewals];

        public void HoldTheNextRenewal() => renewalsToHold = 1;

        public Task TheHeldRenewalHasStarted() => started.Task.WaitAsync(OAuthConnectionScenario.LongestWait);

        public void FinishTheHeldRenewal() => finish.TrySetResult();

        public async Task<RenewedTokens> RefreshTokenAsync(OAuthRefreshContext context, CancellationToken cancellationToken)
        {
            renewals.Enqueue(context);
            var number = renewals.Count;

            if (Interlocked.Exchange(ref renewalsToHold, 0) == 1)
            {
                started.TrySetResult();
                await finish.Task.WaitAsync(OAuthConnectionScenario.LongestWait, cancellationToken);
            }

            return new RenewedTokens($"access-{number}", $"refresh-{number}", time.GetUtcNow().AddHours(1));
        }

        public IReadOnlyList<string> ScopesFor(WorkItemRights needed) => throw NotPartOfARenewal();

        public Uri BuildAuthorizationUrl(OAuthFlowContext context) => throw NotPartOfARenewal();

        public Task<RenewedTokens> ExchangeCodeAsync(string code, OAuthFlowContext context, CancellationToken cancellationToken) => throw NotPartOfARenewal();

        private static NotSupportedException NotPartOfARenewal() => new("These scenarios start with a connection that is already signed in.");
    }
}
