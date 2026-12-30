using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>Knows which setting of a connection is its address, and the form an address is kept in.</summary>
    public interface IConnectionAddress
    {
        /// <summary>The sent settings as a connection to that tracker holds them, with the address in the form its API answers on.</summary>
        IReadOnlyList<WorkTrackingSystemConnectionOption> CleanedIn(WorkTrackingSystems tracker, IEnumerable<ConnectionOptionInput> sent);

        bool IsHeldBy(WorkTrackingSystemConnection connection);
    }
}
