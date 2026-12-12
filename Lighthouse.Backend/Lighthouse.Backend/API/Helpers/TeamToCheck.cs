using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;

namespace Lighthouse.Backend.API.Helpers
{
    /// <param name="Stored">The stored Team, with the rolling days its record holds, that the settings are compared with, or null where there is none (a create).</param>
    /// <param name="Unit">The Team on its connection that the rule sets are read from: the stored one, or the new one.</param>
    /// <param name="FoundConnection">The connection found by its id, or null; never a stand-in.</param>
    /// <param name="CanUsePremiumFeatures">Whether the cycle time definitions are checked.</param>
    /// <param name="StoredRefinement">The refinement settings the stored Team keeps, or null where it keeps none or there is no stored Team.</param>
    public sealed record TeamToCheck(
        StoredTeam? Stored,
        TeamOnItsConnection? Unit,
        WorkTrackingSystemConnection? FoundConnection,
        bool CanUsePremiumFeatures,
        RefinementSettings? StoredRefinement);
}
