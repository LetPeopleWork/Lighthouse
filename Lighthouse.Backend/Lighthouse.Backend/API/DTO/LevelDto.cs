using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.API.DTO
{
    /// <param name="Level">The number of the level: 1 for the Teams, 2 for the level above.</param>
    public sealed record LevelDto(int Level, int Ordinal, string UnitSingular, string UnitPlural, string ItemSingular, string ItemPlural, int UnitCount)
    {
        public static LevelDto From(LevelView view)
            => new(new LevelId(view.Level).ToNumber(), view.Ordinal, view.UnitSingular, view.UnitPlural, view.ItemSingular, view.ItemPlural, view.UnitCount);
    }
}
