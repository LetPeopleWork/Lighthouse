using GreenDonut;
using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>Organisation set-up's addition to a connection.</summary>
    [ExtendObjectType("Connection")]
    public class WriteBackMappingsField
    {
        [Cost(10)]
        [SafeToCompress]
        public Task<IReadOnlyList<WriteBackMapping>> GetWriteBackMappings([Parent] IConnectionKey connection, WriteBackMappingsLoader mappings, CancellationToken cancellationToken)
            => mappings.LoadRequiredAsync(connection.ConnectionId, cancellationToken);
    }
}
