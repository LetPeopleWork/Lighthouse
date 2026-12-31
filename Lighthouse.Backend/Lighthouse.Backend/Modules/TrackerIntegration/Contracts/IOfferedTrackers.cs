using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>The trackers this server lets somebody connect.</summary>
    public interface IOfferedTrackers
    {
        IReadOnlyList<WorkTrackingSystems> All { get; }

        /// <summary>
        /// Why nobody can set up a new connection to a tracker, or nothing when they can. Ask it only about a connection that is
        /// not stored: whoever already uses a tracker keeps it.
        /// </summary>
        string? RefusalOf(WorkTrackingSystems tracker);
    }
}
