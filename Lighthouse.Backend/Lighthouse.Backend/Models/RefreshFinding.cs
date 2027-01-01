using System.Text.Json.Serialization;

namespace Lighthouse.Backend.Models
{
    /// <summary>
    /// Something a refresh noticed that an administrator has to fix in the tracker or in Lighthouse, because the
    /// refresh read less than it was asked for. The tracker's own words travel literally, so the screen can build
    /// the sentence in whatever terms the reader uses.
    /// <paramref name="Setting"/> is the setting that is configured wrongly. It is null, and left out of the JSON,
    /// when no setting is wrong, as for cards that could not be read: those are in <paramref name="Seen"/>, each with its reason.
    /// <paramref name="HadANextSource"/> says whether an entry of a parent source list had another entry after
    /// it in the run that raised the finding. It is kept here because the list may have changed by the time
    /// the finding is read, and it defaults to false so that a finding stored without it claims nothing.
    /// </summary>
    public sealed record RefreshFinding(
        RefreshFindingKind Kind,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RefreshFindingSetting? Setting,
        string Named,
        IReadOnlyList<string> Seen,
        bool HadANextSource = false);

    // Stored and sent by name, so the members can be reordered or added to without relabelling a stored finding.
    [JsonConverter(typeof(JsonStringEnumConverter<RefreshFindingKind>))]
    public enum RefreshFindingKind
    {
        NamedLinkMatchedNothing,
        NamedLinkPointsBothWays,
        RelationTypeHasNoDirection,
        RelationTypeNamedWithoutItsEnd,
        RelationTypeCannotBeReadHere,
        ParentSourceMatchedNothing,
        CardsCouldNotBeRead,
    }

    [JsonConverter(typeof(JsonStringEnumConverter<RefreshFindingSetting>))]
    public enum RefreshFindingSetting
    {
        ParentOverrideField,
        DependencyField,
        SizeEstimateField,
        FeatureOwnerField,
        EstimationField,
    }
}
