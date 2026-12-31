using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>What is known about one connection's credential. UNKNOWN means nothing has been observed, which is not healthy.</summary>
    public sealed record ConnectionHealth(
        int ConnectionId,
        string ConnectionName,
        Tracker Tracker,
        ConnectionHealthState State,
        string? Message,
        DateTimeOffset? ObservedAt)
    {
        internal static ConnectionHealth Of(ConnectionHealthDto health) => new(
            health.ConnectionId,
            health.ConnectionName,
            Enum.Parse<WorkTrackingSystems>(health.WorkTrackingSystem).ToSchema(),
            Enum.Parse<ConnectionHealthState>(health.State),
            health.Message,
            health.ObservedAt is { } observed ? new DateTimeOffset(DateTime.SpecifyKind(observed, DateTimeKind.Utc)) : null);
    }
}
