using GreenDonut;
using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>Organisation set-up's addition to a connection and to a connection to choose from.</summary>
    [ExtendObjectType(typeof(IConnectionKey))]
    public class AdditionalFieldsField
    {
        [Cost(10)]
        [SafeToCompress]
        public Task<IReadOnlyList<AdditionalField>> GetAdditionalFields([Parent] IConnectionKey connection, AdditionalFieldsLoader fields, CancellationToken cancellationToken)
            => fields.LoadRequiredAsync(connection.ConnectionId, cancellationToken);
    }
}
