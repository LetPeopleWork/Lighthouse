using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>Reads and saves what one level of a connection writes back, apart from the rest of the connection.</summary>
    public class WriteBackMappingsAdministrationService(
        IConnectionReader connectionReader,
        IConnectionSaveService connectionSaveService)
        : IWriteBackMappingsAdministration
    {
        public Task<WriteBackMappingsOutcome> Read(int connectionId, CancellationToken cancellationToken)
        {
            var connection = connectionReader.Find(connectionId);

            return Task.FromResult<WriteBackMappingsOutcome>(connection is null
                ? new WriteBackMappingsOutcome.ConnectionNotFound()
                : new WriteBackMappingsOutcome.Read([.. connection.WriteBackMappingDefinitions], connection.ConcurrencyToken));
        }

        public IReadOnlyDictionary<int, IReadOnlyList<WriteBackMappingDefinition>> ByConnection()
            => connectionReader.All().ToDictionary(connection => connection.Id, IReadOnlyList<WriteBackMappingDefinition> (connection) => [.. connection.WriteBackMappingDefinitions]);

        public async Task<WriteBackMappingsOutcome> Set(int connectionId, WriteBackAppliesTo appliesTo, IReadOnlyList<WriteBackMappingDefinition> mappings, Guid concurrencyToken, bool premiumFeaturesLicensed, CancellationToken cancellationToken)
        {
            var save = await connectionSaveService.Open(connectionId, cancellationToken);
            if (save is null)
            {
                return new WriteBackMappingsOutcome.ConnectionNotFound();
            }

            var connection = save.Connection;
            if (connection.ConcurrencyToken != concurrencyToken)
            {
                return new WriteBackMappingsOutcome.ChangedMeanwhile();
            }

            // Only adding or changing is refused, so a mapping left over from a Premium time can still be removed.
            if (!premiumFeaturesLicensed && connection.AddsOrChangesWriteBackMappings(appliesTo, mappings))
            {
                return new WriteBackMappingsOutcome.NotLicensed();
            }

            // Asked before the merge, which leaves out a mapping onto a predefined field instead of refusing it.
            var targetRefusals = connection.WriteBackTargetRefusals(mappings);
            connection.ReplaceWriteBackMappingsOf(appliesTo, mappings);

            List<string> refusals = [.. targetRefusals, .. connection.WriteBackMappingRefusals()];
            if (refusals.Count > 0)
            {
                return new WriteBackMappingsOutcome.Refused(refusals);
            }

            // No tracker reads write-back mappings, so a change to them starts no update.
            await connectionSaveService.Commit(save, concurrencyToken, false, cancellationToken);

            return new WriteBackMappingsOutcome.Saved([.. connection.WriteBackMappingDefinitions], connection.ConcurrencyToken);
        }
    }
}
