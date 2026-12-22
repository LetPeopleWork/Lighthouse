using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    public interface IWriteBackMappingsAdministration
    {
        Task<WriteBackMappingsOutcome> Read(int connectionId, CancellationToken cancellationToken);

        Task<WriteBackMappingsOutcome> Set(int connectionId, WriteBackAppliesTo appliesTo, IReadOnlyList<WriteBackMappingDefinition> mappings, Guid concurrencyToken, bool premiumFeaturesLicensed, CancellationToken cancellationToken);
    }
}
