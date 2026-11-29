using Lighthouse.Backend.Models.OAuth;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    public interface IOAuthCredentialReader
    {
        OAuthCredential? FindForConnection(int connectionId);

        IReadOnlyDictionary<int, OAuthCredential> AllByConnection();
    }
}
