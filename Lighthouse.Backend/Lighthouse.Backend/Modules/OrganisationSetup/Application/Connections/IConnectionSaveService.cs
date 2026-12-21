using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    public interface IConnectionSaveService
    {
        Task<ConnectionSaveHandle?> Open(int connectionId, CancellationToken cancellationToken);

        Task<ConnectionSaveOutcome> Commit(ConnectionSaveHandle handle, Guid? concurrencyToken, bool startUpdates, CancellationToken cancellationToken);
    }

    // The caller edits Connection between Open and Commit.
    public sealed record ConnectionSaveHandle(WorkTrackingSystemConnection Connection)
    {
        public int ConnectionId => Connection.Id;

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

    /// <summary>A connection default as it stands: the field it names, for Estimation the whole bundle, and for parent sources the whole list as text.</summary>
    public sealed record NamedField(int? FieldId, string? FieldName, EstimationBundle? Bundle = null, string? SourcesText = null)
    {
        public static readonly NamedField Nothing = new(null, null);

        // A rename keeps the field, so it is not a change of the default; for Estimation the unit, the
        // non-numeric switch and the categories are part of the default too.
        public bool IsTheSameDefaultAs(NamedField other)
            => FieldId == other.FieldId && Equals(Bundle, other.Bundle) && SourcesText == other.SourcesText;

        /// <summary>How the log names the default, or null when it names no field.</summary>
        public string? Description => Bundle is null || FieldName is null ? FieldName : DescribeTheEstimation(FieldName, Bundle);

        private static string DescribeTheEstimation(string fieldName, EstimationBundle bundle)
            => bundle.UseNonNumericEstimation
                ? $"{bundle.NamedWith(fieldName)}, categories [{string.Join(", ", bundle.CategoryValues)}]"
                : bundle.NamedWith(fieldName);
    }

    public sealed record ConnectionSaveOutcome(IReadOnlyList<AdditionalFieldInUse> FieldsInUse)
    {
        public bool Refused => FieldsInUse.Count > 0;
    }
}
