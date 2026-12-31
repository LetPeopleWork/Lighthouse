using GreenDonut;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>The connections whose defaults are asked about at the same time, read at once and with services of their own.</summary>
    public class ConnectionDefaultsLoader(IServiceScopeFactory scopes, IBatchScheduler batchScheduler, DataLoaderOptions options)
        : BatchDataLoader<int, WorkTrackingSystemConnection>(batchScheduler, options)
    {
        protected override async Task<IReadOnlyDictionary<int, WorkTrackingSystemConnection>> LoadBatchAsync(IReadOnlyList<int> keys, CancellationToken cancellationToken)
        {
            await using var scope = scopes.CreateAsyncScope();
            var connections = scope.ServiceProvider.GetRequiredService<IConnectionReader>().All();

            return connections.Where(connection => keys.Contains(connection.Id)).ToDictionary(connection => connection.Id);
        }
    }
}
