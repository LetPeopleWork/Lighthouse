using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>Deletes a connection, unless something is still set up on it.</summary>
    public sealed class ConnectionRemoval(IConnectionReader connections, IConnectionStore store, ConnectionInUsePolicy inUse)
    {
        public async Task<ConnectionRemovalOutcome> Remove(int connectionId)
        {
            if (!connections.Exists(connectionId))
            {
                return new ConnectionRemovalOutcome.NotFound();
            }

            if (inUse.RefusalToDelete(connectionId) is { } reason)
            {
                return new ConnectionRemovalOutcome.InUse(reason);
            }

            store.Remove(connectionId);
            await store.SaveChanges();

            return new ConnectionRemovalOutcome.Removed();
        }
    }
}
