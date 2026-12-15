using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Services.Implementation
{
    /// <summary>Whether the owner of a Features list is there at all.</summary>
    public class FeatureListOwners(IUnitReader units)
    {
        public bool TeamExists(int teamId) => units.Exists(UnitId.ForTeam(teamId));

        /// <summary>The level on the next place up from the upper unit's level, or why there is none.</summary>
        public Task<LevelAboveUnit> LevelAboveUnit(int upperUnitId, CancellationToken cancellationToken) => units.LevelAboveUnit(upperUnitId, cancellationToken);

        public string? UpperUnitName(int upperUnitId) => units.FindPortfolio(upperUnitId)?.Name;
    }
}
