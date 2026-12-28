using Lighthouse.Backend.Models.OAuth;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth
{
    public interface IOAuthSignIn
    {
        Task<Uri> InitiateAsync(int connectionId, CancellationToken cancellationToken);

        Task<OAuthCompleteResult> CompleteAsync(string code, string state, CancellationToken cancellationToken);
    }
}
