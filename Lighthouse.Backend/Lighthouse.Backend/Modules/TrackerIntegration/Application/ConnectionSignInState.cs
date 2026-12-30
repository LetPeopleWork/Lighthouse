using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>How a connection stands with its sign-in at the tracker, read from the sign-in stored for it, or from there being none.</summary>
    public sealed record ConnectionSignInState
    {
        private ConnectionSignInState()
        {
        }

        public bool NeedsReconnect { get; private init; }

        /// <summary>What the sign-in may do; null for a connection that is not signed in at its tracker.</summary>
        public WorkItemRights? GrantedRights { get; private init; }

        /// <summary>The connection writes back, and its sign-in may only read.</summary>
        public bool NeedsConsent { get; private init; }

        public static ConnectionSignInState Of(WorkTrackingSystemConnection connection, OAuthCredential? storedSignIn)
        {
            var signsIn = AuthenticationMethodSchema.SignsInAtTheTracker(connection);
            if (storedSignIn is null)
            {
                return new ConnectionSignInState { NeedsReconnect = signsIn };
            }

            return new ConnectionSignInState
            {
                NeedsReconnect = storedSignIn.Status is OAuthCredentialStatus.RefreshFailed or OAuthCredentialStatus.Disconnected,
                GrantedRights = signsIn ? storedSignIn.ConsentedRightsOn(connection) : null,
                NeedsConsent = signsIn && storedSignIn.LacksRightsFor(connection),
            };
        }
    }
}
