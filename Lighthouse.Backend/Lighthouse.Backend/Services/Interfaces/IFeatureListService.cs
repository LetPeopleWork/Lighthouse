using System.Security.Claims;

namespace Lighthouse.Backend.Services.Interfaces
{
    /// <summary>The Features list of an owner, read once and complete: its rows, their parents and who works on them today.</summary>
    public interface IFeatureListService
    {
        bool LeafUnitExists(int leafUnitId);

        /// <summary>
        /// The Features of an upper unit in forecast order, without those the caller may not read, with what each waits
        /// on, which leaf units the caller may read are at work on them, and the parents the caller may read.
        /// </summary>
        Task<FeatureListRead> ForUpperUnitAsync(ClaimsPrincipal user, int upperUnitId, CancellationToken cancellationToken);

        /// <summary>The Features a leaf unit works on across upper units, read and filtered as an upper unit's are.</summary>
        Task<FeatureListRead> ForLeafUnitAsync(ClaimsPrincipal user, int leafUnitId, CancellationToken cancellationToken);
    }
}
