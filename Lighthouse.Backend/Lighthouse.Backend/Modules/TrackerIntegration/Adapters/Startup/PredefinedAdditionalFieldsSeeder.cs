using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Seeding;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Startup
{
    /// <summary>
    /// Gives every stored connection the predefined fields its tracker contributes, so a connection created before
    /// they were stored at create and save, or restored from a backup, has them with a stable id before anyone reads it.
    /// </summary>
    public sealed class PredefinedAdditionalFieldsSeeder(
        IConnectionReader connections,
        IConnectionStore store,
        IPredefinedAdditionalFields predefinedAdditionalFields,
        ILogger<PredefinedAdditionalFieldsSeeder> logger) : ISeeder
    {
        public async Task Seed()
        {
            var changed = connections.All().Where(RegisteredNewly).ToList();
            if (changed.Count == 0)
            {
                return;
            }

            foreach (var connection in changed)
            {
                store.Update(connection);
            }

            try
            {
                await store.SaveChanges();
            }
#pragma warning disable CA1031 // A start-up step that cannot save must not keep the host from starting; the next start or save repairs the rows.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                logger.LogWarning(exception, "The predefined additional fields of connections {ConnectionIds} could not be stored; the next start or save of the connection stores them", string.Join(", ", changed.Select(connection => connection.Id)));
            }
        }

        private bool RegisteredNewly(WorkTrackingSystemConnection connection)
        {
            try
            {
                return connection.RegisterPredefinedFields(predefinedAdditionalFields.For(connection));
            }
#pragma warning disable CA1031 // One connection that cannot be reconciled must not keep the others from being reconciled.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                logger.LogWarning(exception, "The predefined additional fields of connection {ConnectionId} could not be worked out; the next start or save of the connection stores them", connection.Id);
                return false;
            }
        }
    }
}
