using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>Reads and saves a connection's Additional Fields on their own, apart from the rest of the connection.</summary>
    public class AdditionalFieldsAdministrationService(
        IConnectionReader connectionReader,
        IConnectionSaveService connectionSaveService,
        IPredefinedAdditionalFields predefinedAdditionalFields,
        IConnectionCheck connectionCheck,
        ICryptoService cryptoService,
        ILicenseService licenseService)
        : IAdditionalFieldsAdministration
    {
        public Task<AdditionalFieldsOutcome> Read(int connectionId, CancellationToken cancellationToken)
        {
            var connection = connectionReader.Find(connectionId);

            return Task.FromResult<AdditionalFieldsOutcome>(connection is null
                ? new AdditionalFieldsOutcome.ConnectionNotFound()
                : new AdditionalFieldsOutcome.Read(FieldsOf(connection), connection.ConcurrencyToken));
        }

        public async Task<AdditionalFieldsOutcome> Set(int connectionId, IReadOnlyList<AdditionalFieldDefinition> fields, Guid concurrencyToken, bool startUpdates, CancellationToken cancellationToken)
        {
            var save = await connectionSaveService.Open(connectionId, cancellationToken);
            if (save is null)
            {
                return new AdditionalFieldsOutcome.ConnectionNotFound();
            }

            var connection = save.Connection;
            if (connection.ConcurrencyToken != concurrencyToken)
            {
                return new AdditionalFieldsOutcome.ChangedMeanwhile();
            }

            var asItWouldBe = connection.CopyWithAdditionalFields(fields);
            if (AddsAField(connection, fields) && !LicenceHolds(asItWouldBe))
            {
                return new AdditionalFieldsOutcome.NotLicensed();
            }

            if (await RefusalOfTheTracker(asItWouldBe) is { } refusal)
            {
                return new AdditionalFieldsOutcome.NotAccepted(refusal);
            }

            connection.ChangeAdditionalFields(fields);

            var outcome = await connectionSaveService.Commit(save, concurrencyToken, startUpdates, cancellationToken);

            return outcome.Refused
                ? new AdditionalFieldsOutcome.InUse(AdditionalFieldInUse.Refusal(outcome.FieldsInUse))
                : new AdditionalFieldsOutcome.Saved(FieldsOf(connection), connection.ConcurrencyToken);
        }

        // Only adding can be refused for the licence, so a connection left with more fields than the plan allows
        // can still be corrected and cleaned up one field at a time.
        private static bool AddsAField(WorkTrackingSystemConnection connection, IReadOnlyList<AdditionalFieldDefinition> wanted)
            => wanted.Any(field => !connection.HoldsStoredField(field.Id));

        private bool LicenceHolds(WorkTrackingSystemConnection connection)
            => licenseService.CanUsePremiumFeatures()
                || FreeTierAdditionalFields.Allows(connection.AdditionalFieldDefinitions.Count(field => !field.IsPredefined));

        private IReadOnlyList<AdditionalFieldDefinition> FieldsOf(WorkTrackingSystemConnection connection)
            => connection.AdditionalFieldsAsServed(predefinedAdditionalFields.For(connection));

        // A secret this instance cannot read is never handed to the tracker, which would refuse it the way it refuses
        // an expired one.
        private async Task<string?> RefusalOfTheTracker(WorkTrackingSystemConnection connection)
        {
            if (ConnectionSecrets.FieldsThatCannotBeRead(connection, cryptoService).FirstOrDefault() is { } lost)
            {
                return $"The stored {lost} cannot be read with the current encryption key. Enter it again to store it under the key this instance uses now.";
            }

            var verdict = await connectionCheck.Check(connection);

            return verdict.IsValid ? null : verdict.Message;
        }
    }
}
