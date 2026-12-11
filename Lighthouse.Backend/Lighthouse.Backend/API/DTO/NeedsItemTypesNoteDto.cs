using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.API.DTO
{
    /// <param name="Level">The number of the level of the unit: 1 for the Teams, 2 for the level above.</param>
    /// <param name="ConnectionName">Null when the unit's connection no longer exists, so the box can leave the name out rather than show it empty.</param>
    public sealed record NeedsItemTypesNoteDto(int Level, int UnitId, string UnitName, string? ConnectionName)
    {
        public static NeedsItemTypesNoteDto From(NeedsItemTypesNote note) => new(new LevelId(note.UnitKind).ToNumber(), note.UnitId, note.UnitName, note.ConnectionName);
    }
}
