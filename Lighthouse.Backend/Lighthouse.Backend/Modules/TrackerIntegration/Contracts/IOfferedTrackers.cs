using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>The trackers this server lets somebody connect.</summary>
    public interface IOfferedTrackers
    {
        IReadOnlyList<WorkTrackingSystems> All { get; }
    }
}
