using HotChocolate;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>What the upgrade left for a System Admin to act on or know.</summary>
    [GraphQLName("UpgradeNotes")]
    public sealed record UpgradeNotesAnswer(IReadOnlyList<NeedsItemTypesAnswer> NeedsItemTypes, IReadOnlyList<TypeOnBothLevelsAnswer> TypesOnBothLevels, IReadOnlyList<MovedItemAnswer> MovedItems)
    {
        public static UpgradeNotesAnswer Of(UpgradeNotesView notes)
            => new(
                [.. notes.NeedsItemTypes.Select(note => new NeedsItemTypesAnswer(note.Level.ToNumber(), note.UnitId, note.UnitName, note.ConnectionName))],
                [.. notes.TypesOnBothLevels.Select(note => new TypeOnBothLevelsAnswer(note.ConnectionId, note.ConnectionName, note.Type))],
                [.. notes.MovedItems.Select(note => new MovedItemAnswer(note.ReferenceId, note.ItemName, note.LostByName, note.HolderName, note.LeftDeliveries))]);
    }

    [GraphQLName("UnitReadingNoTypes")]
    public sealed record NeedsItemTypesAnswer(int Level, int UnitId, string UnitName, string? ConnectionName);

    [GraphQLName("TypeOnBothLevels")]
    public sealed record TypeOnBothLevelsAnswer(int ConnectionId, string ConnectionName, string Type);

    [GraphQLName("MovedItem")]
    public sealed record MovedItemAnswer(string ReferenceId, string ItemName, string LostByName, string HolderName, IReadOnlyList<string> LeftDeliveries);
}
