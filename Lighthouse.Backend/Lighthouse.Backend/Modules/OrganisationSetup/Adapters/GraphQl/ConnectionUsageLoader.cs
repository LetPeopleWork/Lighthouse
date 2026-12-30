using GreenDonut;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>The use of all connections asked about at the same time, counted at once and with services of its own.</summary>
    public class ConnectionUsageLoader(IServiceScopeFactory scopes, IBatchScheduler batchScheduler, DataLoaderOptions options)
        : BatchDataLoader<int, ConnectionUsageAnswer>(batchScheduler, options)
    {
        protected override async Task<IReadOnlyDictionary<int, ConnectionUsageAnswer>> LoadBatchAsync(IReadOnlyList<int> keys, CancellationToken cancellationToken)
        {
            await using var scope = scopes.CreateAsyncScope();
            var usage = scope.ServiceProvider.GetRequiredService<IWorkTrackingSystemConnectionUsage>().ByConnection();

            return keys.ToDictionary(connection => connection, connection => ConnectionUsageAnswer.Of(usage.GetValueOrDefault(connection, ConnectionUsage.Unused)));
        }
    }
}
