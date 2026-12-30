namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>Why the connection is still there.</summary>
    /// <param name="Message">A sentence that is shown as it stands.</param>
    public sealed record DeleteConnectionRefusal(DeleteConnectionRefusalReason Reason, string Message);
}
