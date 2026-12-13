using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Services.Implementation
{
    /// <summary>Whether the owner of a Features list is there at all.</summary>
    public class FeatureListOwners(IUnitReader units)
    {
        public bool PortfolioExists(int portfolioId) => units.Exists(UnitId.ForPortfolio(portfolioId));

        public bool TeamExists(int teamId) => units.Exists(UnitId.ForTeam(teamId));

        public string? UpperUnitName(int upperUnitId) => units.FindPortfolio(upperUnitId)?.Name;
    }
}
