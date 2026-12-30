using GreenDonut;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>
    /// The connections one request asks about, read at once. Each load has services of its own, so two loads share no
    /// database context.
    /// </summary>
    public class ConnectionLoader(IServiceScopeFactory scopes, IBatchScheduler batchScheduler, DataLoaderOptions options)
        : BatchDataLoader<int, ListedConnection>(batchScheduler, options)
    {
        /// <summary>Every connection, after which each of them is answered without reading it again.</summary>
        public async Task<IReadOnlyList<ListedConnection>> LoadAll()
        {
            var listed = await Read();
            foreach (var connection in listed)
            {
                SetCacheEntry(connection.Id, Task.FromResult<ListedConnection?>(connection));
            }

            return listed;
        }

        protected override async Task<IReadOnlyDictionary<int, ListedConnection>> LoadBatchAsync(IReadOnlyList<int> keys, CancellationToken cancellationToken)
            => (await Read()).Where(connection => keys.Contains(connection.Id)).ToDictionary(connection => connection.Id);

        private async Task<IReadOnlyList<ListedConnection>> Read()
        {
            await using var scope = scopes.CreateAsyncScope();
            return scope.ServiceProvider.GetRequiredService<ConnectionList>().All();
        }
    }
}
