namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>An item that is there but cannot be read, by the name a person knows it by and with what is wrong.</summary>
    public sealed record UnreadableItem(string Name, string Reason);
}
