namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>What the upgrade left for a System Admin to act on: units that read no item types, and types a connection lists on both levels.</summary>
    public sealed record UpgradeNotesView(IReadOnlyList<NeedsItemTypesNote> NeedsItemTypes, IReadOnlyList<TypeOnBothLevelsNote> TypesOnBothLevels);
}
