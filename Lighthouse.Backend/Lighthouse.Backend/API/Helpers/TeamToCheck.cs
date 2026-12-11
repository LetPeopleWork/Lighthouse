using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.API.Helpers
{
    /// <param name="Stored">The stored Team the settings are compared with, or null where there is none (a create).</param>
    /// <param name="Unit">The Team on its connection that the rule sets are read from: the stored one, or the new one.</param>
    /// <param name="FoundConnection">The connection found by its id, or null; never a stand-in.</param>
    /// <param name="CanUsePremiumFeatures">Whether the cycle time definitions are checked.</param>
    /// <param name="StoredThroughputHistoryDays">The rolling days the stored Team's record holds; null where there is no stored Team.</param>
    public sealed record TeamToCheck(
        TeamOnItsConnection? Stored,
        TeamOnItsConnection? Unit,
        WorkTrackingSystemConnection? FoundConnection,
        bool CanUsePremiumFeatures,
        int? StoredThroughputHistoryDays = null);
}
