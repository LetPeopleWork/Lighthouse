using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.API.Helpers
{
    /// <param name="OnItsConnection">The stored Team on its connection.</param>
    /// <param name="ThroughputHistoryDays">The days the Team's capacity record looks back, which the Team's own column no longer answers.</param>
    public sealed record StoredTeam(TeamOnItsConnection OnItsConnection, int ThroughputHistoryDays);
}
