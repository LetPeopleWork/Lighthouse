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
            foreach (var connection in connections.All())
            {
                await Reconcile(connection);
            }
        }

        // One save per connection, so a connection that cannot be stored does not take the others with it.
#pragma warning disable CA1031 // A start-up step must not keep the host from starting; the next start or save of the connection stores the rows.
        private async Task Reconcile(WorkTrackingSystemConnection connection)
        {
            try
            {
                if (!connection.RegisterPredefinedFields(predefinedAdditionalFields.For(connection)))
                {
                    return;
                }

                store.Update(connection);
                await store.SaveChanges();
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "The predefined additional fields of connection {ConnectionId} could not be stored; the next start or save of the connection stores them", connection.Id);
            }
        }
#pragma warning restore CA1031
    }
}
