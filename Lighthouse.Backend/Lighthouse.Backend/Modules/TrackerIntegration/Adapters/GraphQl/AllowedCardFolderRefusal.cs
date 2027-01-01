namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>Why a folder was not allowed.</summary>
    /// <param name="Message">A sentence that is shown as it stands.</param>
    public sealed record AllowedCardFolderRefusal(string Message);
}
