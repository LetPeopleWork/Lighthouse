using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    public interface IAdditionalFieldsAdministration
    {
        Task<AdditionalFieldsOutcome> Read(int connectionId, CancellationToken cancellationToken);

        Task<AdditionalFieldsOutcome> Set(int connectionId, IReadOnlyList<AdditionalFieldDefinition> fields, Guid concurrencyToken, bool startUpdates, CancellationToken cancellationToken);
    }
}
