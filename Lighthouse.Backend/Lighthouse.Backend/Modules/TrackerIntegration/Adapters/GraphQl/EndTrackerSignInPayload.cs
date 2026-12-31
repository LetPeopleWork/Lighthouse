namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>No refusal means the connection holds no grant any more.</summary>
    public sealed record EndTrackerSignInPayload(TrackerSignInRefusal? Refusal);
}
