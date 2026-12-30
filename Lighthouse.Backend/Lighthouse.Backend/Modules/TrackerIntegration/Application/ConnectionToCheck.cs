using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>What an admin entered and wants tried at the tracker.</summary>
    /// <param name="ConnectionId">The stored connection that is being edited; null for one that is being created.</param>
    public sealed record ConnectionToCheck(int? ConnectionId, WorkTrackingSystems Tracker, string SignInMethod, IReadOnlyList<ConnectionOptionInput> Options);
}
