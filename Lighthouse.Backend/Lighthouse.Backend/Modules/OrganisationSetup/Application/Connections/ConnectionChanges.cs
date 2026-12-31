using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>Creates and edits a connection, and says why when it does not.</summary>
    public sealed class ConnectionChanges(
        IConnectionSaveService saves,
        IConnectionStore store,
        IPredefinedAdditionalFields predefinedAdditionalFields,
        IConnectionAddress address,
        ConnectionLicence licence,
        IOfferedTrackers offeredTrackers)
    {
        public async Task<ConnectionChangeOutcome> Create(NewConnection wanted)
        {
            var connection = wanted.AsConnection(address);
            if (offeredTrackers.RefusalOf(connection.WorkTrackingSystem) is { } notOffered)
            {
                return new ConnectionChangeOutcome.NotAccepted.TrackerNotOffered(notOffered);
            }

            if (RefusalToStore(connection, fieldsSent: true, mappingsSent: true) is { } refusal)
            {
                return refusal;
            }

            connection.RegisterPredefinedFields(predefinedAdditionalFields.For(connection));
            store.Add(connection);
            await store.SaveChanges();

            return new ConnectionChangeOutcome.Stored(connection);
        }

        public async Task<ConnectionChangeOutcome> Edit(ConnectionEdit edit)
        {
            if (await saves.Open(edit.ConnectionId, CancellationToken.None) is not { } save)
            {
                return new ConnectionChangeOutcome.NotFound();
            }

            var defaults = edit.Defaults is { } sent ? new DefaultsInASave(save, sent, edit.NewFieldsByPlaceholder) : null;
            if (RefusalBeforeTheChange(edit, save.Connection, defaults) is { } refusal)
            {
                return refusal;
            }

            Change(save.Connection, edit);

            if (defaults?.RefusalOfTheConnection() is { } refusedDefault)
            {
                return refusedDefault;
            }

            defaults?.Hold();

            return RefusalToStore(save.Connection, fieldsSent: edit.AdditionalFields is not null, mappingsSent: edit.WriteBackMappings is not null)
                ?? OutcomeOf(await saves.Commit(save, edit.Version, edit.StartUpdates, CancellationToken.None), save.Connection);
        }

        // An outdated edit is refused first. It would otherwise be told that a field it removes is in use, about a
        // connection the admin is not looking at.
        private ConnectionChangeOutcome? RefusalBeforeTheChange(ConnectionEdit edit, WorkTrackingSystemConnection stored, DefaultsInASave? defaults)
        {
            if (edit.IsOutdatedFor(stored))
            {
                return new ConnectionChangeOutcome.ChangedMeanwhile();
            }

            if (defaults?.RefusalOfTheTracker() is { } unsupported)
            {
                return unsupported;
            }

            // Read as an empty list it would remove the stored address, which nobody asked for by not mentioning it.
            return edit.Options is null && address.IsHeldBy(stored) ? new ConnectionChangeOutcome.NotAccepted.OptionsLeftOut() : null;
        }

        private void Change(WorkTrackingSystemConnection stored, ConnectionEdit edit)
        {
            stored.ChangeSettings(edit.Name, edit.SignInMethod, address.CleanedIn(stored.WorkTrackingSystem, edit.Options ?? []));

            if (edit.AdditionalFields is { } fields)
            {
                stored.ChangeAdditionalFields(fields);
            }

            if (edit.WriteBackMappings is { } mappings)
            {
                stored.ReplaceWriteBackMappings(mappings);
            }
        }

        // A save that sends no fields or mappings changes none, so a connection holding more than the plan allows can
        // still be renamed.
        private ConnectionChangeOutcome? RefusalToStore(WorkTrackingSystemConnection connection, bool fieldsSent, bool mappingsSent)
        {
            if (connection.WriteBackMappingRefusals() is { Count: > 0 } reasons)
            {
                return new ConnectionChangeOutcome.NotAccepted.MappingsRefused(reasons);
            }

            var licensed = (!fieldsSent || licence.CoversFields(connection.AdditionalFieldDefinitions))
                && (!mappingsSent || licence.CoversWriteBack(connection.WriteBackMappingDefinitions));

            return licensed ? null : new ConnectionChangeOutcome.NotLicensed();
        }

        private static ConnectionChangeOutcome OutcomeOf(ConnectionSaveOutcome saved, WorkTrackingSystemConnection connection)
        {
            if (saved.SecretMissing is not null)
            {
                return new ConnectionChangeOutcome.SecretNeeded();
            }

            return saved.Refused
                ? new ConnectionChangeOutcome.NotAccepted.FieldsInUse(saved.FieldsInUse)
                : new ConnectionChangeOutcome.Stored(connection);
        }
    }
}
