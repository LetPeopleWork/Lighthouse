namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>An item type a copy takes off a level.</summary>
    public sealed record RemovedItemType(int Level, string Type);
}
