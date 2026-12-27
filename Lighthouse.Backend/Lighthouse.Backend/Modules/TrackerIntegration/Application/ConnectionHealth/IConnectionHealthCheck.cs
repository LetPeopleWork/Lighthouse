using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.ConnectionHealth;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth
{
    /// <summary>
    /// The one answer to "is this connection's credential working". Three things record a verdict: a
    /// refresh for that connection ended, an administrator pressed Test connection, or nothing had
    /// heard from the connection in long enough that somebody had to ask.
    ///
    /// Only <see cref="ClaimAndCheckAsync"/> takes a cancellation token, and only because a background
    /// service enters through it: it must stop when the host stops. The others cannot honour one —
    /// their reads are synchronous and <c>ValidateConnection</c> deliberately does not page — so a token
    /// there would be a parameter every implementation ignores.
    /// </summary>
    public interface IConnectionHealthCheck
    {
        /// <summary>
        /// Asks the work tracking system, once, right now, and records what it answered.
        /// Null when no connection has that id.
        /// </summary>
        Task<ConnectionHealthDto?> TestConnectionAsync(int connectionId);

        /// <summary>
        /// A refresh reached the tracker, authenticated against it and read real data back, which is the
        /// strongest evidence available that the credential works — stronger than Test connection, which
        /// reads one trivial record. So it records health rather than merely clearing the failure before
        /// it. Erasing the verdict instead is what sent an administrator who had just checked a
        /// connection back to "not checked yet" after the next hourly refresh, with nothing on screen to
        /// say what had undone their check.
        /// </summary>
        Task RecordRefreshSucceededAsync(WorkTrackingSystemConnection connection);

        /// <summary>
        /// A refresh failed. The failure itself carries no status code by the time it arrives here, so
        /// the connection is asked to validate itself and the classification comes from that answer.
        /// </summary>
        Task RecordRefreshFailedAsync(WorkTrackingSystemConnection connection);

        /// <summary>
        /// Claims the connection if its verdict is missing or recorded before the cutoff, and only then
        /// asks it and records the answer. Two instances that both find one stale ask it once between
        /// them rather than once each.
        /// </summary>
        Task ClaimAndCheckAsync(int connectionId, DateTime cutoff, DateTime now, CancellationToken cancellationToken);
    }
}
