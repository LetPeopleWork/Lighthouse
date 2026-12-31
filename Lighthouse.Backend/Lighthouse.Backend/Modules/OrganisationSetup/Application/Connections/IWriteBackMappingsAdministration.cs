using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    public interface IWriteBackMappingsAdministration
    {
        Task<WriteBackMappingsOutcome> Read(int connectionId, CancellationToken cancellationToken);

        /// <summary>The mappings of every connection, read at once, for a list of them.</summary>
        IReadOnlyDictionary<int, IReadOnlyList<WriteBackMappingDefinition>> ByConnection();

        Task<WriteBackMappingsOutcome> Set(int connectionId, WriteBackAppliesTo appliesTo, IReadOnlyList<WriteBackMappingDefinition> mappings, Guid concurrencyToken, bool premiumFeaturesLicensed, CancellationToken cancellationToken);
    }
}
