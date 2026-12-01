namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>An item type a connection lists on both levels, in the mapping's spelling.</summary>
    public sealed record TypeOnBothLevelsNote(int ConnectionId, string ConnectionName, string Type);
}
