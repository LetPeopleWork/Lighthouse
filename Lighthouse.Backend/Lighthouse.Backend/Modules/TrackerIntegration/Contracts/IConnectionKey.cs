namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>What another context needs to add something of its own to a connection.</summary>
    public interface IConnectionKey
    {
        int ConnectionId { get; }
    }
}
