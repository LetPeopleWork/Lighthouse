using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.API.DTO
{
    public record WorkItemEstimateDto(double? Value, string? DisplayValue, string? Unit)
    {
        public static WorkItemEstimateDto? For(UnitOnItsConnection owner, WorkItemBase item)
            => Of(FlowItemEstimate.Of(owner, item));

        public static WorkItemEstimateDto? Of(FlowItemEstimate? estimate)
            => estimate is null ? null : new WorkItemEstimateDto(estimate.Value, estimate.DisplayValue, estimate.Unit);
    }
}
