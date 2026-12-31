using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    public interface IAdditionalFieldsAdministration
    {
        Task<AdditionalFieldsOutcome> Read(int connectionId, CancellationToken cancellationToken);

        /// <summary>The fields of every connection, read at once, for a list of them.</summary>
        IReadOnlyDictionary<int, IReadOnlyList<AdditionalFieldDefinition>> ByConnection();

        Task<AdditionalFieldsOutcome> Set(int connectionId, IReadOnlyList<AdditionalFieldDefinition> fields, Guid concurrencyToken, bool startUpdates, CancellationToken cancellationToken);
    }
}
