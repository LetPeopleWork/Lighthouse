using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    /// <summary>Forecasting's addition to a row of items.</summary>
    [ExtendObjectType("FlowItem")]
    public class FlowItemForecastField
    {
        /// <summary>Null for a Work Item and for a Feature that is no longer stored.</summary>
        [Cost(10)]
        [SafeToCompress]
        public async Task<ItemForecastAnswer?> GetForecasts([Parent] IFlowItemKey row, FlowItemForecastLoader forecasts, CancellationToken cancellationToken)
            => row.FeatureId is { } featureId ? await forecasts.LoadAsync(featureId, cancellationToken) : null;
    }
}
