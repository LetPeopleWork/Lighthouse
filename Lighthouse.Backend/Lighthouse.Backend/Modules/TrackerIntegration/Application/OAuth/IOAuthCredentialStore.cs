using Lighthouse.Backend.Models.OAuth;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth
{
    public interface IOAuthCredentialStore
    {
        OAuthCredential? FindForConnection(int connectionId);

        void Add(OAuthCredential credential);

        void Update(OAuthCredential credential);

        void Remove(OAuthCredential credential);

        Task Save();
    }
}
