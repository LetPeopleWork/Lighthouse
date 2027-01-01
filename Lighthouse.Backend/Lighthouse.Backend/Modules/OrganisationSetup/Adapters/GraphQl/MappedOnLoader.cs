using GreenDonut;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>The connections that map each level, read once however many levels are asked about.</summary>
    public class MappedOnLoader(IServiceScopeFactory scopes, IBatchScheduler batchScheduler, DataLoaderOptions options)
        : BatchDataLoader<int, IReadOnlyList<string>>(batchScheduler, options)
    {
        protected override async Task<IReadOnlyDictionary<int, IReadOnlyList<string>>> LoadBatchAsync(IReadOnlyList<int> keys, CancellationToken cancellationToken)
        {
            await using var scope = scopes.CreateAsyncScope();
            var mapped = (await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().ConnectionsMappingEachLevel(cancellationToken))
                .ToDictionary(level => level.Level.ToNumber(), level => level.ConnectionNames);

            return keys.ToDictionary(level => level, level => mapped.GetValueOrDefault(level) ?? []);
        }
    }
}
