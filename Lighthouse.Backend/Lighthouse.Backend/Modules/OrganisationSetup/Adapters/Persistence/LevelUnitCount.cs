using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Microsoft.EntityFrameworkCore;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>Every unit carries the level it sits on, so a level counts its units without knowing its place.</summary>
    public sealed class LevelUnitCount(LighthouseAppContext context) : ILevelUnitCount
    {
        public Task<int> UnitsOn(LevelId level, CancellationToken cancellationToken)
            => context.Set<Unit>().CountAsync(unit => unit.LevelId == level.Id, cancellationToken);
    }
}
