namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>The folders Lighthouse may read after a change. With a refusal the list is as it was before.</summary>
    public sealed record AllowedCardFoldersPayload(IReadOnlyList<string> Folders, AllowedCardFolderRefusal? Refusal);
}
