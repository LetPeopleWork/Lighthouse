namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>An item the upgrade gave to another upper unit: who lost it, who holds it, and the active Deliveries of the loser it left.</summary>
    public sealed record MovedItemNote(string ReferenceId, string ItemName, string LostByName, string HolderName, IReadOnlyList<string> LeftDeliveries);
}
