using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup
{
    /// <summary>
    /// Moves the defaults kept per kind of unit onto the levels, once per connection: a connection that holds no level
    /// defaults yet gets a row for every level the organisation holds, so every following unit keeps reading what it read.
    /// A connection that holds any is left alone, so a later start never fills a level added since or undoes an admin's edit.
    /// </summary>
    public sealed class LevelDefaultsSeeder(
        IConnectionReader connections,
        IConnectionStore store,
        IOrganisationStructureStore structureStore,
        ILogger<LevelDefaultsSeeder> logger) : ISeeder
    {
        public async Task Seed()
        {
            if (await structureStore.Load(CancellationToken.None) is not { } structure)
            {
                return;
            }

            foreach (var connection in connections.All().Where(connection => !connection.HoldsLevelDefaults))
            {
                await Fill(connection, structure);
            }
        }

        // One connection that cannot be stored must not keep the others from being filled, nor the installation from
        // starting: its rows are dropped again, and the next start or a save of the connection fills it.
        private async Task Fill(WorkTrackingSystemConnection connection, OrganisationStructure structure)
        {
            LevelDefaultsFromTheKind.HoldOnEveryLevel(connection, structure);
            try
            {
                await store.SaveChanges();
                logger.LogInformation("Connection {ConnectionName} now holds its defaults per level", connection.Name);
            }
            catch (DbUpdateException exception)
            {
                connection.ForgetEveryLevelsDefaults();
                logger.LogWarning(exception, "The defaults of connection {ConnectionName} could not be stored per level; its following units read no default until the next start or a save of the connection", connection.Name);
            }
        }
    }
}
