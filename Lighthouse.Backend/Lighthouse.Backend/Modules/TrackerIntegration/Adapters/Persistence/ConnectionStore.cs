using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence
{
    internal sealed class ConnectionStore(IRepository<WorkTrackingSystemConnection> connections, IOAuthCredentialStore signIns) : IConnectionStore
    {
        public void Add(WorkTrackingSystemConnection connection) => connections.Add(connection);

        public void Update(WorkTrackingSystemConnection connection) => connections.Update(connection);

        public void Remove(int connectionId) => connections.Remove(connectionId);

        // The row goes instead of being emptied: a token renewal that is still running would fill an emptied one
        // again with tokens for the former address, but finds nothing to update once the row is gone.
        public void SignOut(int connectionId)
        {
            if (signIns.FindForConnection(connectionId) is { } signIn)
            {
                signIns.Remove(signIn);
            }
        }

        public void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity connection, Guid clientToken)
            => connections.ApplyConcurrencyTokenForEdit(connection, clientToken);

        public Task SaveChanges() => connections.Save();
    }
}
