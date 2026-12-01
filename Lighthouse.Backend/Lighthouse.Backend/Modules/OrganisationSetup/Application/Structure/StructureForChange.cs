using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <param name="Structure">The structure as it was read, to be changed and saved.</param>
    /// <param name="ReadToken">The concurrency token the structure carried when it was read; the save succeeds only while it still carries it.</param>
    public sealed record StructureForChange(OrganisationStructure Structure, Guid ReadToken);
}
