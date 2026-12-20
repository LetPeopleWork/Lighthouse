using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <summary>
    /// Deletes every stored mapping row on a held level its connection's tracker cannot fill. It runs at every start and
    /// after every level add or removal, since an older release, a hand edit or a level that moves can leave such a row
    /// behind. It deletes without a word: nobody chose those rows for a level the tracker cannot fill. Running it again
    /// deletes nothing more.
    /// </summary>
    public sealed class ConnectionMappingSweep(
        IConnectionMappingStore mappingStore,
        IOrganisationStructureStore structureStore,
        IConnectionReader connections)
    {
        public async Task Run(CancellationToken cancellationToken)
        {
            if (await structureStore.Load(cancellationToken) is not { } structure)
            {
                return;
            }

            var reachByConnection = connections.All().ToDictionary(connection => connection.Id, connection => LevelsInReach.Of(structure, connection.WorkTrackingSystem));
            // Only the levels this read saw out of reach are named, so a row a mapping write adds meanwhile is never deleted.
            foreach (var mapping in (await mappingStore.All(cancellationToken)).Where(mapping => reachByConnection.ContainsKey(mapping.ConnectionId)))
            {
                var outOfReach = reachByConnection[mapping.ConnectionId].OutOfReach(mapping);
                if (outOfReach.Count > 0)
                {
                    await mappingStore.DeleteRowsOn(mapping.ConnectionId, outOfReach, cancellationToken);
                }
            }
        }
    }
}
