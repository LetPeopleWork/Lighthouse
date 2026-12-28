namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth
{
    public interface IStoredOAuthGrant
    {
        Task SaveAsync(int connectionId, OAuthTokens tokens);

        Task DisconnectAsync(int connectionId, CancellationToken cancellationToken);
    }
}
