using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class TrackerFields
    {
        [ChecksAccessItself("Says what each supported tracker needs and reads no stored connection.")]
        [SafeToCompress]
        public IReadOnlyList<TrackerTemplate> GetTrackers([Service] IWorkTrackingSystemFactory templates)
            => [.. Enum.GetValues<WorkTrackingSystems>().Select(tracker => TrackerTemplate.Of(templates.CreateDefaultConnectionForWorkTrackingSystem(tracker)))];
    }
}
