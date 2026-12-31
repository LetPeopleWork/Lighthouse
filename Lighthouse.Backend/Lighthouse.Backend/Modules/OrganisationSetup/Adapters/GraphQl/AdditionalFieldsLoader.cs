using GreenDonut;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>The fields of all connections asked about at the same time, read at once and with services of their own.</summary>
    public class AdditionalFieldsLoader(IServiceScopeFactory scopes, IBatchScheduler batchScheduler, DataLoaderOptions options)
        : BatchDataLoader<int, IReadOnlyList<AdditionalField>>(batchScheduler, options)
    {
        protected override async Task<IReadOnlyDictionary<int, IReadOnlyList<AdditionalField>>> LoadBatchAsync(IReadOnlyList<int> keys, CancellationToken cancellationToken)
        {
            await using var scope = scopes.CreateAsyncScope();
            var fields = scope.ServiceProvider.GetRequiredService<IAdditionalFieldsAdministration>().ByConnection();

            return keys.ToDictionary(connection => connection, connection => (IReadOnlyList<AdditionalField>)[.. fields.GetValueOrDefault(connection, []).Select(AdditionalField.Of)]);
        }
    }
}
