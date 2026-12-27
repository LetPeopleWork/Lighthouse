using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>How predictable the throughput of a unit was in the range.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class PredictabilityFields
    {
        /// <param name="view">Only a leaf unit has a forecast filter, so for any other unit the view changes nothing.</param>
        [Cost(10)]
        [SafeToCompress]
        public PredictabilityScore GetPredictability([Parent] FlowMetricsOfRange range, MeasuredUnits units, IThroughputViewQuery throughputView, IUnitMetrics metrics, ThroughputViewChoice view = ThroughputViewChoice.Unfiltered)
        {
            var unit = range.UnitAmong(units).Unit;

            return PredictabilityScore.Of(unit is Team leafUnit
                ? throughputView.PredictabilityScore(leafUnit, range.Start, range.End, view.ToThroughputView())
                : metrics.PredictabilityScore(unit, range.Start, range.End));
        }

        [Cost(10)]
        [SafeToCompress]
        public PredictabilityComparison GetPredictabilityComparison([Parent] FlowMetricsOfRange range, MeasuredUnits units, IUnitMetrics metrics)
            => PredictabilityComparison.Of(metrics.PredictabilityScoreComparison(range.UnitAmong(units).Unit, range.Start, range.End));
    }
}
