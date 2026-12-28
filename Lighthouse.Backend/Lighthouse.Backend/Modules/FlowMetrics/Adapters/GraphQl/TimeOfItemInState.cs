using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public sealed record TimeOfItemInState(FlowItem Item, double Days);
}
