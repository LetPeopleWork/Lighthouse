using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public sealed record NamedCycleTimeItem<TItem>(TItem Item, NamedCycleTimeValue Value) where TItem : WorkItemBase;
}
