using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    public class ConnectionCheck(IWorkTrackingConnectorFactory connectorFactory) : IConnectionCheck
    {
        public Task<ConnectionValidationResult> Check(WorkTrackingSystemConnection connection)
            => connectorFactory.GetWorkTrackingConnector(connection.WorkTrackingSystem).ValidateConnection(connection);
    }
}
