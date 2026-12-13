namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>
    /// What the upgrade left for a System Admin to act on or know: units that read no item types, types a connection lists
    /// on both levels, and items it gave to another upper unit.
    /// </summary>
    public sealed record UpgradeNotesView(IReadOnlyList<NeedsItemTypesNote> NeedsItemTypes, IReadOnlyList<TypeOnBothLevelsNote> TypesOnBothLevels, IReadOnlyList<MovedItemNote> MovedItems);
}
