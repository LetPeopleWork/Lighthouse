using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    // The caller edits Connection between Open and Commit.
    public sealed record ConnectionSaveHandle(WorkTrackingSystemConnection Connection)
    {
        public int ConnectionId => Connection.Id;

        // The address and the credentials as they were stored when the save was opened, before the caller's edit.
        internal WorkTrackingSystemConnection AsOpened { get; } = Connection.CopyOfTheSignIn();

        internal Guid VersionAsOpened { get; } = Connection.ConcurrencyToken;

        // What each Team and each Portfolio on the connection asked the tracker for when the save was opened, by id.
        public IReadOnlyDictionary<int, string> TeamFetchesBeforeSave { get; init; } = new Dictionary<int, string>();

        public IReadOnlyDictionary<int, string> PortfolioFetchesBeforeSave { get; init; } = new Dictionary<int, string>();

        // Where each Team and each Portfolio read its parent from when the save was opened, by id. A fetch can move
        // for other reasons, so only this says how many owners the parent sources moved.
        public IReadOnlyDictionary<int, string> TeamParentSourcesBeforeSave { get; init; } = new Dictionary<int, string>();

        public IReadOnlyDictionary<int, string> PortfolioParentSourcesBeforeSave { get; init; } = new Dictionary<int, string>();

        internal FetchShapes FetchShapesBeforeSave => new(TeamFetchesBeforeSave, PortfolioFetchesBeforeSave, TeamParentSourcesBeforeSave, PortfolioParentSourcesBeforeSave);

        // Kept by name as well as id, because the save may rename or remove the field a default named.
        public IReadOnlyDictionary<ConnectionDefaultSetting, NamedField> DefaultsBeforeSave { get; init; } = new Dictionary<ConnectionDefaultSetting, NamedField>();

        // A field created by this same save has no id until it is stored, so the default is pointed at it afterwards.
        public Dictionary<ConnectionDefaultSetting, AdditionalFieldDefinition> DefaultsAddedInThisSave { get; } = [];

        public NamedField DefaultBeforeSave(ConnectionDefaultSetting setting) => DefaultsBeforeSave.GetValueOrDefault(setting, NamedField.Nothing);

        // Kept with their names, because once the edit removes a field the connection no longer knows what it was called.
        public IReadOnlyDictionary<int, string> StoredFieldsBeforeSave { get; init; } = new Dictionary<int, string>();

        public bool Removes(int fieldId)
            => StoredFieldsBeforeSave.ContainsKey(fieldId) && !Connection.HoldsStoredField(fieldId);

        public List<RemovedAdditionalField> RemovedFields()
            => [.. StoredFieldsBeforeSave.Where(field => Removes(field.Key)).Select(field => new RemovedAdditionalField(field.Key, field.Value))];
    }
}
