using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>One place to read a parent from. Only a field of the connection has an id.</summary>
    public sealed record ConnectionParentSource(ParentSourceKind Kind, int? AdditionalFieldId)
    {
        internal static IReadOnlyList<ConnectionParentSource>? ListOf(ParentSources? list)
            => list is null ? null : [.. list.Entries.Select(entry => new ConnectionParentSource(entry.Kind, entry.AdditionalFieldDefinitionId))];
    }
}
