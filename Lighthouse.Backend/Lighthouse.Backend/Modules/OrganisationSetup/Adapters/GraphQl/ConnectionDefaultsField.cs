using GreenDonut;
using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>Organisation set-up's addition to a connection and to a connection to choose from.</summary>
    [ExtendObjectType(typeof(IConnectionKey))]
    public class ConnectionDefaultsField
    {
        [Cost(10)]
        [SafeToCompress]
        public async Task<ConnectionDefaultsAnswer> GetDefaults([Parent] IConnectionKey connection, ConnectionDefaultsLoader connections, CancellationToken cancellationToken)
            => ConnectionDefaultsAnswer.Of(await connections.LoadRequiredAsync(connection.ConnectionId, cancellationToken));

        [Cost(10)]
        [SafeToCompress]
        public async Task<IReadOnlyList<ConnectionDefault>> GetSupportedDefaults([Parent] IConnectionKey connection, ConnectionDefaultsLoader connections, CancellationToken cancellationToken)
        {
            var stored = await connections.LoadRequiredAsync(connection.ConnectionId, cancellationToken);

            return [.. SupportedConnectionDefaults.For(stored.WorkTrackingSystem).Select(setting => setting.ToSchema())];
        }
    }
}
