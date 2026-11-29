using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence
{
    public sealed class OAuthCredentialReader(LighthouseAppContext context) : IOAuthCredentialReader
    {
        public OAuthCredential? FindForConnection(int connectionId)
        {
            return context.OAuthCredentials.SingleOrDefault(credential => credential.WorkTrackingSystemConnectionId == connectionId);
        }

        // One row per connection: the table carries a unique index on the connection id, so a duplicate
        // fails here loudly instead of being grouped into a plausible answer.
        public IReadOnlyDictionary<int, OAuthCredential> AllByConnection()
        {
            return context.OAuthCredentials.ToList().ToDictionary(credential => credential.WorkTrackingSystemConnectionId);
        }
    }
}
