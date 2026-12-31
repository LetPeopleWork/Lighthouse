using GreenDonut;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>The mappings of all connections asked about at the same time, read at once and with services of their own.</summary>
    public class WriteBackMappingsLoader(IServiceScopeFactory scopes, IBatchScheduler batchScheduler, DataLoaderOptions options)
        : BatchDataLoader<int, IReadOnlyList<WriteBackMapping>>(batchScheduler, options)
    {
        protected override async Task<IReadOnlyDictionary<int, IReadOnlyList<WriteBackMapping>>> LoadBatchAsync(IReadOnlyList<int> keys, CancellationToken cancellationToken)
        {
            await using var scope = scopes.CreateAsyncScope();
            var mappings = scope.ServiceProvider.GetRequiredService<IWriteBackMappingsAdministration>().ByConnection();

            return keys.ToDictionary(connection => connection, connection => (IReadOnlyList<WriteBackMapping>)[.. mappings.GetValueOrDefault(connection, []).Select(WriteBackMapping.Of)]);
        }
    }
}
