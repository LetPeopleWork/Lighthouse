using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.API.DTO
{
    /// <param name="Level">The number of the level: 1 for the Teams, 2 for the level above.</param>
    public sealed record MappedLevelDto(int Level, int UnitCount, IReadOnlyList<MappedType> Types)
    {
        public static MappedLevelDto From(MappedLevel level) => new(new LevelId(level.Level).ToNumber(), level.UnitCount, level.Types);
    }
}
