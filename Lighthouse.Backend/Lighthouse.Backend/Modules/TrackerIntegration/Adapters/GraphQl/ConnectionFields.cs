using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class ConnectionFields
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [Cost(10)]
        [SafeToCompress]
        public async Task<IReadOnlyList<ConnectionKey>> GetConnections(ConnectionLoader connections)
            => [.. (await connections.LoadAll()).Select(connection => new ConnectionKey(connection.Id))];

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [Cost(10)]
        public async Task<ConnectionKey?> GetConnection(int id, ConnectionLoader connections, CancellationToken cancellationToken)
            => await connections.LoadAsync(id, cancellationToken) is { } connection
                ? new ConnectionKey(connection.Id)
                : throw NoSuchConnection();

        internal static GraphQLException NoSuchConnection()
            => new(ErrorBuilder.New().SetMessage("No such connection.").SetCode(UnitRefusalCodes.NotFound).Build());
    }
}
