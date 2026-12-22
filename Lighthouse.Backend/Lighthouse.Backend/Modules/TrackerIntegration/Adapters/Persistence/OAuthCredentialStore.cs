using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence
{
    public sealed class OAuthCredentialStore(LighthouseAppContext context) : IOAuthCredentialStore
    {
        public OAuthCredential? FindForConnection(int connectionId)
        {
            return context.OAuthCredentials.SingleOrDefault(credential => credential.WorkTrackingSystemConnectionId == connectionId);
        }

        public void Add(OAuthCredential credential)
        {
            context.OAuthCredentials.Add(credential);
        }

        public void Update(OAuthCredential credential)
        {
            context.OAuthCredentials.Update(credential);
        }

        public void Remove(OAuthCredential credential)
        {
            context.OAuthCredentials.Remove(credential);
        }

        public async Task Save()
        {
            await context.SaveChangesAsync();
        }
    }
}
