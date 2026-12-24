using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    public interface IWorkTrackingSystemFactory
    {
        WorkTrackingSystemConnection CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems workTrackingSystem);

        /// <summary>The connection that reads the demo files, holding the field its demo units estimate with.</summary>
        WorkTrackingSystemConnection CreateDemoConnection(AdditionalFieldDefinition estimationField);
    }
}
