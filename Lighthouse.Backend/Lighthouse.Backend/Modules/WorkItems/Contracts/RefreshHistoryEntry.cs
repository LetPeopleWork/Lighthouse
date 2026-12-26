using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>One refresh and the level its unit sits on at the time the history is read.</summary>
    public sealed record RefreshHistoryEntry(RefreshLog Log, LevelId Level);
}
