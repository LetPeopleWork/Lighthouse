using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <param name="Version">The version the edit started from. The edit is refused when someone else saved since.</param>
    /// <param name="Fields">The whole wanted list: a stored field that is left out is removed.</param>
    /// <param name="StartUpdates">Whether the units of the connection are updated now.</param>
    public sealed record AdditionalFieldsEditInput(Guid Version, IReadOnlyList<AdditionalFieldInput> Fields, bool StartUpdates)
    {
        internal IReadOnlyList<AdditionalFieldDefinition> Entered() => [.. Fields.Select(field => field.Entered())];
    }
}
