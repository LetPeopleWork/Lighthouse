namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>No refusal means the connection is gone.</summary>
    public sealed record DeleteConnectionPayload(DeleteConnectionRefusal? Refusal);
}
