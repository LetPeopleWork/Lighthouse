namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth
{
    public interface IFreshOAuthToken
    {
        Task<string> EnsureFreshTokenAsync(int connectionId, CancellationToken cancellationToken);
    }
}
