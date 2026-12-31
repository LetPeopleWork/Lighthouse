using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class TrackerSignInFields
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        public async Task<TrackerSignInPayload> StartTrackerSignIn(
            int connectionId,
            [Service] IConnectionReader connections,
            [Service] ILicenseService licences,
            [Service] IOAuthSignIn signIn,
            CancellationToken cancellationToken)
            => RefusalFor(connectionId, connections, licences) is { } refusal
                ? new TrackerSignInPayload(null, refusal)
                : new TrackerSignInPayload((await signIn.InitiateAsync(connectionId, cancellationToken)).ToString(), null);

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        public async Task<EndTrackerSignInPayload> EndTrackerSignIn(
            int connectionId,
            [Service] IConnectionReader connections,
            [Service] ILicenseService licences,
            [Service] IStoredOAuthGrant storedGrant,
            CancellationToken cancellationToken)
        {
            if (RefusalFor(connectionId, connections, licences) is { } refusal)
            {
                return new EndTrackerSignInPayload(refusal);
            }

            await storedGrant.DisconnectAsync(connectionId, cancellationToken);
            return new EndTrackerSignInPayload(null);
        }

        // A connection that does not exist is named as missing before anything is said about the licence.
        private static TrackerSignInRefusal? RefusalFor(int connectionId, IConnectionReader connections, ILicenseService licences)
        {
            if (connections.Find(connectionId) is null)
            {
                throw ConnectionFields.NoSuchConnection();
            }

            return licences.CanUsePremiumFeatures() ? null : new TrackerSignInRefusal(TrackerSignInRefusalReason.NotPremium);
        }
    }
}
