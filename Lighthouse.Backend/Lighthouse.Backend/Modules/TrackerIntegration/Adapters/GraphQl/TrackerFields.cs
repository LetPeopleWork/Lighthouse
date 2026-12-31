using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class TrackerFields
    {
        [ChecksAccessItself("Says what each offered tracker needs and reads no stored connection.")]
        [SafeToCompress]
        public IReadOnlyList<TrackerTemplate> GetTrackers([Service] IOfferedTrackers offered, [Service] IWorkTrackingSystemFactory templates)
            => [.. offered.All.Select(tracker => TrackerTemplate.Of(templates.CreateDefaultConnectionForWorkTrackingSystem(tracker)))];
    }
}
