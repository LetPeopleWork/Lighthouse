using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    public class PredefinedAdditionalFields(IWorkTrackingConnectorFactory connectorFactory) : IPredefinedAdditionalFields
    {
        public IReadOnlyList<AdditionalFieldDefinition> For(WorkTrackingSystemConnection connection)
            => connectorFactory.GetWorkTrackingConnector(connection.WorkTrackingSystem).GetPredefinedAdditionalFields(connection);
    }
}
