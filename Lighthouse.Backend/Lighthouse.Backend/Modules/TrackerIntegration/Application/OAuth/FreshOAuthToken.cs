using System.Collections.Concurrent;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth
{
    public class FreshOAuthToken(
        IOAuthProviderRegistry providerRegistry,
        IConnectionReader connections,
        IOAuthCredentialStore credentialStore,
        ICryptoService cryptoService,
        TimeProvider timeProvider,
        ILogger<FreshOAuthToken> logger,
        OAuthRefreshOptions refreshOptions) : IFreshOAuthToken
    {
        private static readonly TimeSpan RefreshWindow = TimeSpan.FromMinutes(5);

        private readonly ConcurrentDictionary<int, SemaphoreSlim> connectionLocks = new();

        public FreshOAuthToken(
            IOAuthProviderRegistry providerRegistry,
            IConnectionReader connections,
            IOAuthCredentialStore credentialStore,
            ICryptoService cryptoService,
            TimeProvider timeProvider,
            ILogger<FreshOAuthToken> logger)
            : this(
                providerRegistry,
                connections,
                credentialStore,
                cryptoService,
                timeProvider,
                logger,
                OAuthRefreshOptions.Default)
        {
        }

        public async Task<string> EnsureFreshTokenAsync(int connectionId, CancellationToken cancellationToken)
        {
            // Serialise all OAuth credential access per connection. Both the load (DB read) and the
            // refresh (HTTP call + DB write) share the scoped LighthouseAppContext that the caller's
            // service scope owns; without this lock, parallel callers (e.g. AzureDevOpsWorkTrackingConnector's
            // 8-way work-item fan-out) race EF Core's IConcurrencyDetector on the shared DbContext.
            var semaphore = connectionLocks.GetOrAdd(connectionId, _ => new SemaphoreSlim(1, 1));
            var acquired = await semaphore.WaitAsync(refreshOptions.SemaphoreTimeout, cancellationToken);
            if (!acquired)
            {
                throw new OAuthRefreshTimeoutException(
                    $"Timed out waiting to access OAuth credential for connection {connectionId}.");
            }

            try
            {
                var credential = LoadValidCredentialOrThrow(connectionId);

                if (IsTokenFresh(credential))
                {
                    return cryptoService.Decrypt(credential.AccessToken);
                }

                return await PerformRefreshAsync(connectionId, credential, cancellationToken);
            }
            finally
            {
                semaphore.Release();
            }
        }

        private OAuthCredential LoadValidCredentialOrThrow(int connectionId)
        {
            var credential = credentialStore.FindForConnection(connectionId);
            if (credential is null)
            {
                throw new InvalidOperationException(
                    $"No OAuth credential found for connection {connectionId}. Complete the OAuth connect flow before invoking it.");
            }

            if (credential.Status != OAuthCredentialStatus.Valid)
            {
                throw new OAuthCredentialNotValidException(
                    $"OAuth credential for connection {connectionId} is in status {credential.Status}. Reconnect required.");
            }

            return credential;
        }

        private bool IsTokenFresh(OAuthCredential credential)
        {
            return credential.ExpiresAt - timeProvider.GetUtcNow() > RefreshWindow;
        }

        private async Task<string> PerformRefreshAsync(int connectionId, OAuthCredential credential, CancellationToken cancellationToken)
        {
            var connection = connections.LoadConnectionOrThrow(connectionId);
            var provider = providerRegistry.GetByKey(connection.AuthenticationMethodKey);

            var encryptedClientId = connection.GetWorkTrackingSystemConnectionOptionByKey(OAuthWorkTrackingOptionNames.ClientId);
            var encryptedClientSecret = connection.GetWorkTrackingSystemConnectionOptionByKey(OAuthWorkTrackingOptionNames.ClientSecret);
            var clientId = cryptoService.Decrypt(encryptedClientId);
            var clientSecret = cryptoService.Decrypt(encryptedClientSecret);
            var refreshToken = cryptoService.Decrypt(credential.RefreshToken);
            var tenantId = connection.Options
                .SingleOrDefault(o => o.Key == OAuthWorkTrackingOptionNames.TenantId)?.Value;

            var refreshContext = new OAuthRefreshContext(refreshToken, clientId, clientSecret, tenantId);
            OAuthTokens refreshed;
            try
            {
                refreshed = await provider.RefreshTokenAsync(refreshContext, cancellationToken);
            }
            // Cancellation must propagate without marking the credential failed. So must a stored secret
            // this instance cannot decrypt: marking the credential RefreshFailed would tell the operator the
            // provider turned the token down, and they would go and reissue a credential that was never the
            // problem. The three decrypts above already sit outside this block, but naming the type here
            // means moving one of them inside can no longer quietly restore that misattribution.
            catch (Exception ex) when (ex is not OperationCanceledException and not UnreadableSecretException)
            {
                await MarkRefreshFailedAndThrowAsync(connectionId, credential, connection.AuthenticationMethodKey, ex);
                throw; // unreachable — MarkRefreshFailedAndThrowAsync always throws
            }

            // Assign plaintext and let LighthouseAppContext.EncryptSecrets encrypt on save —
            // the same contract StoredOAuthGrant relies on. Encrypting here
            // would double-encrypt because EncryptSecrets runs on every Modified credential
            // (see ADO #5023).
            credential.AccessToken = refreshed.AccessToken;
            credential.RefreshToken = refreshed.RefreshToken;
            credential.ExpiresAt = refreshed.ExpiresAt;
            credential.UpdatedAt = timeProvider.GetUtcNow();
            credentialStore.Update(credential);
            await credentialStore.Save();

            logger.LogInformation(
                "oauth.token.refreshed {CredentialId} {ConnectionId} {ProviderKey}",
                credential.Id,
                connectionId,
                connection.AuthenticationMethodKey);

            return refreshed.AccessToken;
        }

        private async Task MarkRefreshFailedAndThrowAsync(
            int connectionId,
            OAuthCredential credential,
            string providerKey,
            Exception providerException)
        {
            var fromStatus = credential.Status;
            credential.Status = OAuthCredentialStatus.RefreshFailed;
            credential.UpdatedAt = timeProvider.GetUtcNow();
            credentialStore.Update(credential);
            await credentialStore.Save();

            logger.LogWarning(
                providerException,
                "oauth.token.refresh_failed {CredentialId} {ConnectionId} {ProviderKey} {ErrorType}",
                credential.Id,
                connectionId,
                providerKey,
                providerException.GetType().Name);

            logger.LogInformation(
                "oauth.credential.status_changed {CredentialId} {ConnectionId} {FromStatus} {ToStatus}",
                credential.Id,
                connectionId,
                fromStatus,
                OAuthCredentialStatus.RefreshFailed);

            throw new OAuthRefreshFailedException(
                $"OAuth token refresh failed for connection {connectionId}. Reconnect required.",
                providerException);
        }
    }
}
