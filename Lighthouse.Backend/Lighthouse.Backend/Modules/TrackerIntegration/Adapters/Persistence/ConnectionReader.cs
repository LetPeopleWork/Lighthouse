using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence
{
    internal sealed class ConnectionReader(IRepository<WorkTrackingSystemConnection> connections) : IConnectionReader
    {
        public WorkTrackingSystemConnection? Find(int connectionId) => connections.GetById(connectionId);

        public bool Exists(int connectionId) => connections.Exists(connectionId);

        public IReadOnlyList<WorkTrackingSystemConnection> All() => connections.GetAll().ToList();
    }
}
