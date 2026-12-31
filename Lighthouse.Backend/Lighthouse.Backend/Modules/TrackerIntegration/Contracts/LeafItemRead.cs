using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>
    /// The answer of one complete read. <paramref name="Kept"/> are the reference IDs that stay in the unit; a stored item that is
    /// not among them is gone. <paramref name="InDoubt"/> names the sources that could belong to any stored item; while there is
    /// one, every stored item is kept.
    /// </summary>
    public sealed record LeafItemRead(
        IReadOnlyList<WorkItem> Items,
        IReadOnlySet<string> Kept,
        IReadOnlyList<UnreadableItem> Unreadable,
        IReadOnlyList<string> InDoubt);
}
