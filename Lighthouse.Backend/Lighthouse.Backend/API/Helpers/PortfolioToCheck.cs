using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.API.Helpers
{
    /// <param name="Stored">The stored Portfolio the settings are compared with, or null where there is none (a create).</param>
    /// <param name="Unit">The Portfolio on its connection that the blocked rule set is read from: the stored one, or the new one.</param>
    /// <param name="FoundConnection">The connection found by its id, or null; never a stand-in.</param>
    public sealed record PortfolioToCheck(
        PortfolioOnItsConnection? Stored,
        PortfolioOnItsConnection? Unit,
        WorkTrackingSystemConnection? FoundConnection);
}
