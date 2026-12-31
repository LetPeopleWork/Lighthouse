using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    public class OfferedTrackers : IOfferedTrackers
    {
        public IReadOnlyList<WorkTrackingSystems> All { get; } = Enum.GetValues<WorkTrackingSystems>();
    }
}
