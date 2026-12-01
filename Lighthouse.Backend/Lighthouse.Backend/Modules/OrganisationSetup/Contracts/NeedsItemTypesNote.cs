namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>A unit that reads no item types and so is not refreshed. UnitKind is the stored level key, Team or Portfolio.</summary>
    public sealed record NeedsItemTypesNote(string UnitKind, int UnitId, string UnitName, string ConnectionName);
}
