using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public interface IOrganisationStructureStore
    {
        /// <returns>The stored structure, or null only before the first upgrade has run.</returns>
        Task<OrganisationStructure?> Load(CancellationToken cancellationToken);

        Task Save(OrganisationStructure structure, CancellationToken cancellationToken);

        /// <returns>The stored structure with the token it carries, or null only before the first upgrade has run.</returns>
        Task<StructureForChange?> LoadForChange(CancellationToken cancellationToken);

        /// <returns>False, saving nothing, when another write changed the structure since it was read.</returns>
        Task<bool> SaveIfUnchanged(StructureForChange change, CancellationToken cancellationToken);
    }
}
