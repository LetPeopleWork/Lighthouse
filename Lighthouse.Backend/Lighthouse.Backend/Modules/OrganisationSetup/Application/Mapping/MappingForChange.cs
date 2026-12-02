using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <param name="Mapping">The stored mapping, or the create defaults of a connection with none stored yet.</param>
    /// <param name="Version">The versions of the level rows as they were read; a write takes the rows only while they still carry them.</param>
    public sealed record MappingForChange(ConnectionMapping Mapping, string Version);
}
