using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.API.DTO
{
    public sealed record UpgradeNotesDto(IReadOnlyList<NeedsItemTypesNoteDto> NeedsItemTypes, IReadOnlyList<TypeOnBothLevelsNote> TypesOnBothLevels, IReadOnlyList<MovedItemNote> MovedItems)
    {
        public static UpgradeNotesDto From(UpgradeNotesView notes)
            => new([.. notes.NeedsItemTypes.Select(NeedsItemTypesNoteDto.From)], notes.TypesOnBothLevels, notes.MovedItems);
    }
}
