using System.Diagnostics;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth
{
    public class OAuthSignIn(
        IOAuthProviderRegistry providerRegistry,
        IConnectionReader connections,
        ICryptoService cryptoService,
        IOAuthStateTokenIssuer stateTokenIssuer,
        OAuthCallbackAddress callbackAddress,
        IStoredOAuthGrant storedGrant,
        ILogger<OAuthSignIn> logger) : IOAuthSignIn
    {
        public Task<Uri> InitiateAsync(int connectionId, CancellationToken cancellationToken)
        {
            var connection = connections.LoadConnectionOrThrow(connectionId);
            var provider = providerRegistry.GetByKey(connection.AuthenticationMethodKey);
            var stateToken = stateTokenIssuer.Issue(connectionId, connection.AuthenticationMethodKey);
            var flowContext = BuildFlowContext(connection, provider, stateToken);

            var authorizationUrl = provider.BuildAuthorizationUrl(flowContext);

            logger.LogInformation(
                "oauth.flow.initiated {ConnectionId} {ProviderKey}",
                connectionId,
                connection.AuthenticationMethodKey);

            return Task.FromResult(authorizationUrl);
        }

        public async Task<OAuthCompleteResult> CompleteAsync(string code, string state, CancellationToken cancellationToken)
        {
            var claims = stateTokenIssuer.Verify(state);
            var connection = connections.LoadConnectionOrThrow(claims.ConnectionId);
            var provider = providerRegistry.GetByKey(connection.AuthenticationMethodKey);
            var flowContext = BuildFlowContext(connection, provider, state);

            var start = Stopwatch.GetTimestamp();
            var tokens = await provider.ExchangeCodeAsync(code, flowContext, cancellationToken);
            var durationMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

            await storedGrant.SaveAsync(connection.Id, tokens);

            logger.LogInformation(
                "oauth.flow.completed {ConnectionId} {ProviderKey} {DurationMs} {Scopes}",
                connection.Id,
                connection.AuthenticationMethodKey,
                durationMs,
                flowContext.Scopes);

            return new OAuthCompleteResult(connection.Id, OAuthCredentialStatus.Valid, null);
        }

        private OAuthFlowContext BuildFlowContext(
            WorkTrackingSystemConnection connection,
            IOAuthProvider provider,
            string stateToken)
        {
            var encryptedClientId = connection.GetWorkTrackingSystemConnectionOptionByKey(OAuthWorkTrackingOptionNames.ClientId);
            var encryptedClientSecret = connection.GetWorkTrackingSystemConnectionOptionByKey(OAuthWorkTrackingOptionNames.ClientSecret);
            var clientId = cryptoService.Decrypt(encryptedClientId);
            var clientSecret = cryptoService.Decrypt(encryptedClientSecret);
            var redirectUri = callbackAddress.Resolve();
            var tenantId = connection.Options
                .SingleOrDefault(o => o.Key == OAuthWorkTrackingOptionNames.TenantId)?.Value;

            return new OAuthFlowContext(
                connection.Id,
                connection.AuthenticationMethodKey,
                clientId,
                clientSecret,
                redirectUri,
                stateToken,
                provider.ScopesFor(connection.NeededWorkItemRights),
                tenantId);
        }
    }
}
