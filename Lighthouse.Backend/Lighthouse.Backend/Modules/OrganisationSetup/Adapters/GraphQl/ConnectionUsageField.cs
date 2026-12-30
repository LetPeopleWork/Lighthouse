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
    public class ConnectionUsageField
    {
        [Cost(10)]
        [SafeToCompress]
        public Task<ConnectionUsageAnswer> GetUsedBy([Parent] IConnectionKey connection, ConnectionUsageLoader usage, CancellationToken cancellationToken)
            => usage.LoadRequiredAsync(connection.ConnectionId, cancellationToken);
    }
}
