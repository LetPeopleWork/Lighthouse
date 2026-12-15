using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>An item as a reader sees it on a day: whether it was blocked, and since when the reader may say so.</summary>
    public record BlockedItemReading(WorkItemBase Item, bool IsBlocked, DateTime? BlockedSince);
}
