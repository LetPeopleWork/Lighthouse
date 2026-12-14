using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.API.Helpers
{
    public static class HeldLevels
    {
        /// <summary>Whether the organization holds this upper level, so a unit on it can be listed or created.</summary>
        /// <remarks>Built without the structure, or before the levels are built, only the level above the leaf units exists.</remarks>
        public static async Task<bool> HoldsTheUpperLevel(this IOrganisationStructureQuery? structureQuery, LevelId level, CancellationToken cancellationToken)
            => structureQuery is null || await structureQuery.Structure(cancellationToken) is not StructureRead.Migrated migrated
                ? level == LevelId.Portfolio
                : migrated.Structure.Levels.Any(held => held.Level == level);
    }
}
