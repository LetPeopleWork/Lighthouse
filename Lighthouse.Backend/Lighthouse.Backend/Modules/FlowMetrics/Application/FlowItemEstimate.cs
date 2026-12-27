using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Services.Implementation;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public sealed record FlowItemEstimate(double? Value, string? DisplayValue, string? Unit)
    {
        /// <summary>Null when the unit has no estimation field.</summary>
        public static FlowItemEstimate? Of(UnitOnItsConnection unit, WorkItemBase item)
        {
            var estimate = EstimateNormalizer.EstimateOf(unit, item);
            if (estimate is null)
            {
                return null;
            }

            // Only a value the Estimation chart can place is shown, so a row never claims more than the chart does.
            return estimate.Status == EstimateNormalizationStatus.Mapped
                ? new FlowItemEstimate(estimate.NumericValue, estimate.DisplayValue, unit.EstimationUnit)
                : new FlowItemEstimate(null, null, unit.EstimationUnit);
        }
    }
}
