namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>
    /// The stored items a refresh must not remove. <paramref name="FilesInDoubt"/> are the files whose card could be any stored
    /// item; while there is one, every stored item stays.
    /// </summary>
    public sealed record KeptItems(IReadOnlySet<string> Ids, IReadOnlyList<string> FilesInDoubt);
}
