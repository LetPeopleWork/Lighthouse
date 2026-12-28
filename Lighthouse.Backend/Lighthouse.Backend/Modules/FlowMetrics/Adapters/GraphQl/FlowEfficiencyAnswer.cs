using HotChocolate;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    [GraphQLName("FlowEfficiency")]
    public sealed record FlowEfficiencyAnswer(bool IsConfigured, bool HasDataInScope, double EfficiencyPercent, double TotalDoingDays, double WaitDays)
    {
        public static FlowEfficiencyAnswer Of(FlowEfficiencyInfoDto efficiency)
            => new(efficiency.IsConfigured, efficiency.HasDataInScope, efficiency.EfficiencyPercent, efficiency.TotalDoingDays, efficiency.WaitDays);
    }
}
