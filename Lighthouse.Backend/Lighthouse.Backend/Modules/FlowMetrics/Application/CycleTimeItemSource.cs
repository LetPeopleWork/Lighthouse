using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Where a service finds its items for a Cycle Time: the items closed between two dates, every item that may
    /// have reached a named end state, and how to attach the state transitions a named Cycle Time is measured on.
    /// </summary>
    public sealed record CycleTimeItemSource<TItem>(
        Func<DateTime, DateTime, IReadOnlyCollection<TItem>> ClosedBetween,
        Func<IReadOnlyCollection<TItem>> Candidates,
        Func<IReadOnlyCollection<TItem>, IReadOnlyList<WorkItem>> WithTransitions) where TItem : WorkItemBase;
}
