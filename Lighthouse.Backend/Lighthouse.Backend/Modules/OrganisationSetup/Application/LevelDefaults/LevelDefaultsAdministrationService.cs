using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    public sealed class LevelDefaultsAdministrationService(
        IConnectionReader connections,
        IOrganisationStructureStore structureStore) : ILevelDefaultsAdministration
    {
        public async Task<LevelDefaultsRead> Read(int connectionId, CancellationToken cancellationToken)
        {
            if (connections.Find(connectionId) is not { } connection)
            {
                return new LevelDefaultsRead.ConnectionNotFound(connectionId);
            }

            // Before the first start has built the levels there is no level to hold a default.
            var levels = (await structureStore.Load(cancellationToken))?.Levels.Select(OrganisationStructureQuery.ViewOf) ?? [];
            return new LevelDefaultsRead.Found(connection.Id, connection.WorkTrackingSystem, [.. levels.Select(level => OnLevel(connection, level))]);
        }

        public Task<LevelDefaultsWriteOutcome> Set(int connectionId, LevelId level, LevelDefaultsEdit edit, Guid? version, bool startUpdates, CancellationToken cancellationToken)
            => Task.FromResult<LevelDefaultsWriteOutcome>(new LevelDefaultsWriteOutcome.ConnectionNotFound());

        private static LevelDefaultsOnLevel OnLevel(WorkTrackingSystemConnection connection, LevelView level)
            => new(
                level.Level,
                level.Position,
                SharedSettingCatalogue.OfferedOn(level.Position, connection.WorkTrackingSystem),
                SharedSettingCatalogue.KeptOn(level.Position, connection.WorkTrackingSystem, connection.DefaultsFor(level.Level)),
                connection.VersionOfDefaultsOn(level.Level));
    }
}
