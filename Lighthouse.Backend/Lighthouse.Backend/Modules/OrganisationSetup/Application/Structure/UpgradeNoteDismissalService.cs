using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public sealed class UpgradeNoteDismissalService(
        IOrganisationStructureStore structureStore,
        IConnectionMappingStore mappingStore,
        IUpgradeNoteDismissalStore dismissalStore) : IUpgradeNoteDismissal
    {
        public async Task<LevelWriteOutcome> DismissTypeOnBothLevels(int connectionId, string type)
        {
            var structure = await structureStore.Load(CancellationToken.None);
            if (structure is null)
            {
                return new LevelWriteOutcome.NotFound();
            }

            var mappings = await mappingStore.All(CancellationToken.None);
            var shown = mappings
                .Where(mapping => mapping.ConnectionId == connectionId)
                .SelectMany(mapping => mapping.TypesOnBothLevelsIn(structure))
                .FirstOrDefault(candidate => ItemTypeSpelling.AreSame(candidate, type));
            if (shown is null)
            {
                return new LevelWriteOutcome.NotFound();
            }

            // A pair dismissed already is the same line dismissed again, so the dismissal is done either way.
            await dismissalStore.Dismiss(connectionId, shown, CancellationToken.None);
            return new LevelWriteOutcome.Done();
        }
    }
}
