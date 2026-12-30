namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>A connection in an answer. Whoever answers with one gives only this key; what the connection holds is read by it.</summary>
    public sealed record ConnectionKey(int ConnectionId) : IConnectionKey;
}
