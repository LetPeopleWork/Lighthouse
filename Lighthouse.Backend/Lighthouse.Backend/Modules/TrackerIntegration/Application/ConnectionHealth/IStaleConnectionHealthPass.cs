namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth
{
    /// <summary>
    /// Not a loop that asks every tracker on a schedule. It asks only connections whose last answer is
    /// missing or older than the staleness threshold — so a connection something refreshes is never
    /// asked at all, and on an instance where every connection belongs to a unit the cost is nothing.
    /// What it is for is the connection no unit uses, which nothing else will ever ask about, and which
    /// used to read "not checked" for as long as the process lived.
    /// </summary>
    public interface IStaleConnectionHealthPass
    {
        /// <summary>
        /// Asks the connections whose verdict is missing or older than the staleness threshold, and
        /// records what they answered. Leaves every other connection alone — that is what keeps this
        /// from being a recurring outbound call per connection, and it is the whole reason the rule is
        /// expressed as an age rather than as a cadence.
        /// </summary>
        Task RefreshStaleVerdictsAsync(CancellationToken cancellationToken);
    }
}
