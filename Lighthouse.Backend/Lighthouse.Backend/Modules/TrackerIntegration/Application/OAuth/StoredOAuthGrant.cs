using Lighthouse.Backend.Models.OAuth;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth
{
    public class StoredOAuthGrant(
        IOAuthCredentialStore credentialStore,
        TimeProvider timeProvider,
        ILogger<StoredOAuthGrant> logger) : IStoredOAuthGrant
    {
        public async Task SaveAsync(int connectionId, OAuthTokens tokens)
        {
            UpsertValidCredential(connectionId, tokens);
            await credentialStore.Save();
        }

        public async Task DisconnectAsync(int connectionId, CancellationToken cancellationToken)
        {
            var credential = credentialStore.FindForConnection(connectionId);
            if (credential is null)
            {
                logger.LogDebug(
                    "oauth.credential.status_changed {ConnectionId} {FromStatus} {ToStatus}",
                    connectionId,
                    "None",
                    OAuthCredentialStatus.Disconnected);
                return;
            }

            var fromStatus = credential.Status;
            credential.Status = OAuthCredentialStatus.Disconnected;
            credential.AccessToken = string.Empty;
            credential.RefreshToken = string.Empty;
            credential.UpdatedAt = timeProvider.GetUtcNow();
            credentialStore.Update(credential);
            await credentialStore.Save();

            logger.LogInformation(
                "oauth.credential.status_changed {CredentialId} {ConnectionId} {FromStatus} {ToStatus}",
                credential.Id,
                connectionId,
                fromStatus,
                OAuthCredentialStatus.Disconnected);
        }

        private void UpsertValidCredential(int connectionId, OAuthTokens tokens)
        {
            var existing = credentialStore.FindForConnection(connectionId);
            var now = timeProvider.GetUtcNow();

            if (existing is not null)
            {
                existing.AccessToken = tokens.AccessToken;
                existing.RefreshToken = tokens.RefreshToken;
                existing.ExpiresAt = tokens.ExpiresAt;
                existing.Status = OAuthCredentialStatus.Valid;
                existing.UpdatedAt = now;
                existing.GrantedRights = tokens.GrantedRights;
                credentialStore.Update(existing);
                return;
            }

            credentialStore.Add(new OAuthCredential
            {
                WorkTrackingSystemConnectionId = connectionId,
                AccessToken = tokens.AccessToken,
                RefreshToken = tokens.RefreshToken,
                ExpiresAt = tokens.ExpiresAt,
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = now,
                GrantedRights = tokens.GrantedRights,
            });
        }
    }
}
