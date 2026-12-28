using System.Security.Claims;
using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>What there is to say about the Feature sizes. Each answer is worked out only when it is asked for.</summary>
    [ExtendObjectType("FeatureSizes")]
    public class FeatureSizesFields
    {
        [Cost(10)]
        [SafeToCompress]
        public async Task<IReadOnlyList<FlowItem>> GetItems([Parent] FeatureSizesOfRange sizes, MeasuredUnits units, FeatureSizeReader reader, FlowItemReader flowItems, ClaimsPrincipal user, CancellationToken cancellationToken)
            => (await sizes.Listed(() => Read(sizes.Range, units, reader, flowItems, user, cancellationToken))).Items;

        [Cost(10)]
        [SafeToCompress]
        public async Task<int> GetHiddenCount([Parent] FeatureSizesOfRange sizes, MeasuredUnits units, FeatureSizeReader reader, FlowItemReader flowItems, ClaimsPrincipal user, CancellationToken cancellationToken)
            => (await sizes.Listed(() => Read(sizes.Range, units, reader, flowItems, user, cancellationToken))).HiddenCount;

        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<PercentileAnswer> GetPercentiles([Parent] FeatureSizesOfRange sizes, MeasuredUnits units, IUnitSizeMetrics metrics)
            => PercentileAnswer.AllOf(metrics.Percentiles(sizes.Range.UnitAmong(units).Unit, sizes.Range.Start, sizes.Range.End));

        [Cost(10)]
        [SafeToCompress]
        public PercentileComparison GetComparison([Parent] FeatureSizesOfRange sizes, MeasuredUnits units, IUnitSizeMetrics metrics)
            => PercentileComparison.Of(metrics.PercentilesComparison(sizes.Range.UnitAmong(units).Unit, sizes.Range.Start, sizes.Range.End));

        private static async Task<ListedFeatureSizes> Read(FlowMetricsOfRange range, MeasuredUnits units, FeatureSizeReader reader, FlowItemReader flowItems, ClaimsPrincipal user, CancellationToken cancellationToken)
        {
            var unit = range.UnitAmong(units);
            var sizes = unit is PortfolioOnItsConnection upperUnit
                ? await reader.Of(upperUnit, range.Start, range.End, user, cancellationToken)
                : await reader.Of((Team)unit.Unit, range.Start, range.End, user, cancellationToken);

            return new ListedFeatureSizes(flowItems.RowsOfSized(unit, sizes.Items), sizes.LeftOut.Count);
        }
    }
}
