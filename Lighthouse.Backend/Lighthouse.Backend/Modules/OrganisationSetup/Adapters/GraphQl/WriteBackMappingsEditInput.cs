using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <param name="Version">The version the edit started from. The edit is refused when someone else saved since.</param>
    /// <param name="Mappings">The whole wanted list of the named level; other levels keep theirs.</param>
    public sealed record WriteBackMappingsEditInput(Guid Version, IReadOnlyList<WriteBackMappingInput> Mappings)
    {
        internal IReadOnlyList<WriteBackMappingDefinition> Entered(WriteBackAppliesTo appliesTo) => [.. Mappings.Select(mapping => mapping.Entered(appliesTo))];
    }
}
