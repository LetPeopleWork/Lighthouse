using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>
    /// Until units have a table of their own, the Teams are the units of the Team level and the Portfolios those of
    /// the Portfolio level; a level with any other key holds none.
    /// </summary>
    public sealed class LevelUnitCount(LighthouseAppContext context) : ILevelUnitCount
    {
        public Task<int> UnitsOn(LevelId level, CancellationToken cancellationToken)
        {
            if (level == LevelId.Team)
            {
                return context.Teams.CountAsync(cancellationToken);
            }

            return level == LevelId.Portfolio ? context.Portfolios.CountAsync(cancellationToken) : Task.FromResult(0);
        }
    }
}
