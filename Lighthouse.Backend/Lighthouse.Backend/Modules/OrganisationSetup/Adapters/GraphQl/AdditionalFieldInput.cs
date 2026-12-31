using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <param name="Id">Left out for a field that is new.</param>
    public sealed record AdditionalFieldInput(int? Id, string DisplayName, string Reference)
    {
        internal AdditionalFieldDefinition Entered() => new() { Id = Math.Max(Id ?? 0, 0), DisplayName = DisplayName, Reference = Reference };
    }
}
