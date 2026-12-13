using System.Security.Claims;

namespace Lighthouse.Backend.Services.Interfaces
{
    /// <summary>The Features list of an owner, read once and complete: its rows, their parents and who works on them today.</summary>
    public interface IFeatureListService
    {
        bool PortfolioExists(int portfolioId);

        bool TeamExists(int teamId);

        /// <summary>
        /// The Features of a Portfolio in forecast order, without those the caller may not read, with what each waits
        /// on, which Teams the caller may read are at work on them, and the parents the caller may read.
        /// </summary>
        Task<FeatureListRead> ForPortfolioAsync(ClaimsPrincipal user, int portfolioId, CancellationToken cancellationToken);

        /// <summary>The Features a Team works on across Portfolios, read and filtered as a Portfolio's are.</summary>
        Task<FeatureListRead> ForTeamAsync(ClaimsPrincipal user, int teamId, CancellationToken cancellationToken);
    }
}
