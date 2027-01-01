using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>
    /// The answer of one complete read for a unit above the lowest level. What is kept, what could not be read and what is in
    /// doubt mean the same as in <see cref="LeafItemRead"/>.
    /// </summary>
    public sealed record UpperItemRead(
        IReadOnlyList<Feature> Items,
        IReadOnlySet<string> Kept,
        IReadOnlyList<UnreadableItem> Unreadable,
        IReadOnlyList<string> InDoubt);
}
