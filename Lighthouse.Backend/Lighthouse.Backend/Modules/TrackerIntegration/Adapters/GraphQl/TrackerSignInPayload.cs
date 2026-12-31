namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>The address at the provider to open, or why there is none.</summary>
    public sealed record TrackerSignInPayload(string? AuthorizationUrl, TrackerSignInRefusal? Refusal);
}
