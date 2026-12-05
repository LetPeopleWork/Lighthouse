using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence
{
    internal sealed class ConnectionStore(IRepository<WorkTrackingSystemConnection> connections) : IConnectionStore
    {
        public void Add(WorkTrackingSystemConnection connection) => connections.Add(connection);

        public void Update(WorkTrackingSystemConnection connection) => connections.Update(connection);

        public void Remove(int connectionId) => connections.Remove(connectionId);

        public void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity connection, Guid clientToken)
            => connections.ApplyConcurrencyTokenForEdit(connection, clientToken);

        public Task SaveChanges() => connections.Save();
    }
}
