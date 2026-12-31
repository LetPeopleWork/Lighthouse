using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    public class ConnectionValidationService(
        IConnectionReader connectionReader,
        IConnectionCredentials connectionCredentials,
        IConnectionCheck connectionCheck,
        IConnectionAddress connectionAddress,
        IOfferedTrackers offeredTrackers)
        : IConnectionValidationService
    {
        public async Task<ConnectionValidationResult?> Validate(ConnectionToCheck entered)
        {
            var proposed = new WorkTrackingSystemConnection { WorkTrackingSystem = entered.Tracker, AuthenticationMethodKey = entered.SignInMethod };
            proposed.Options.AddRange(connectionAddress.CleanedIn(entered.Tracker, entered.Options));

            if (entered.ConnectionId is { } id)
            {
                if (connectionReader.Find(id) is not { } stored)
                {
                    return null;
                }

                proposed.Id = stored.Id;
                proposed.AdditionalFieldDefinitions.AddRange(stored.AdditionalFieldDefinitions);
            }

            return await Validate(proposed);
        }

        public async Task<ConnectionValidationResult> Validate(WorkTrackingSystemConnection proposed)
        {
            var stored = proposed.Id == 0 ? null : connectionReader.Find(proposed.Id);
            if (stored?.WorkTrackingSystem != proposed.WorkTrackingSystem && offeredTrackers.RefusalOf(proposed.WorkTrackingSystem) is { } notOffered)
            {
                return ConnectionValidationResult.Failure("tracker_not_offered", notOffered);
            }

            if (stored is not null)
            {
                switch (connectionCredentials.Judge(stored, proposed))
                {
                    case CredentialReentry.SecretMissing missing:
                        var secret = missing.OptionKeys[0];
                        var asThePageShowsIt = AuthenticationMethodSchema.GetDisplayNameOfSecret(proposed.WorkTrackingSystem, proposed.AuthenticationMethodKey, secret);
                        return ConnectionValidationResult.Failure("secret_required", $"The address changed. Enter the {asThePageShowsIt} again.", fieldName: secret);
                    case CredentialReentry.SignInNeeded:
                        return ConnectionValidationResult.Failure("sign_in_required", "The address changed. Sign in again.");
                    case CredentialReentry.AddressKept:
                        connectionCredentials.Fill(stored, proposed);
                        break;
                    case CredentialReentry.EnteredAgain:
                        // A sign-in is stored under the connection's id. At another address only what was typed
                        // may be used, so the check goes out as one of a connection that is not stored yet.
                        proposed.Id = 0;
                        break;
                }
            }

            if (proposed.Id == 0)
            {
                connectionCredentials.EncryptTyped(proposed);
            }

            // Sending a credential the instance can no longer read would have the work tracking system answer by
            // refusing it, and an operator reads that as an expired token and re-issues one that was never the
            // problem. Asking the same question the connection screen asks costs one read per stored secret and
            // stops the request before it leaves the machine.
            if (connectionCredentials.SecretsThatCannotBeRead(proposed).FirstOrDefault() is { } lost)
            {
                return ConnectionValidationResult.Failure(
                    "secret_cannot_be_read",
                    $"The stored {lost} cannot be read with the current encryption key. Enter it again to store it under the key this instance uses now.",
                    fieldName: lost);
            }

            return await connectionCheck.Check(proposed);
        }
    }
}
