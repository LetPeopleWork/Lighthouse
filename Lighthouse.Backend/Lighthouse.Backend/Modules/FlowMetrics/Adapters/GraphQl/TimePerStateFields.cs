using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>Where the time of the items went that a unit worked on in the range.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class TimePerStateFields
    {
        [Cost(10)]
        [SafeToCompress]
        public TimePerState GetTimePerState([Parent] FlowMetricsOfRange range, MeasuredUnits units, IUnitMetrics metrics, IReadOnlyList<int>? itemIds = null, int? definitionId = null)
            => TimePerState.Of(metrics.CumulativeStateTime(range.UnitAmong(units).Unit, range.Start, range.End, itemIds, definitionId));

        [Cost(10)]
        [SafeToCompress]
        public TimeInState GetTimeInState([Parent] FlowMetricsOfRange range, MeasuredUnits units, IUnitMetrics metrics, ItemListReader itemList, string state, IReadOnlyList<int>? itemIds = null)
        {
            if (string.IsNullOrWhiteSpace(state))
            {
                throw FlowMetricsRefusals.InvalidRequest(TimeInStateRefusalSentences.StateMustNotBeEmpty);
            }

            var unit = range.UnitAmong(units);
            var time = metrics.CumulativeStateTimeItems(unit.Unit, state, range.Start, range.End, itemIds);
            var rows = itemList.Numbered(unit, [.. time.Items.Select(item => item.WorkItemId)]);

            return TimeInState.Of(time, rows);
        }

        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<TimePerStateCandidate> GetTimePerStateCandidates([Parent] FlowMetricsOfRange range, MeasuredUnits units, IUnitMetrics metrics)
            => TimePerStateCandidate.AllOf(metrics.CumulativeStateTimeCandidates(range.UnitAmong(units).Unit, range.Start, range.End));
    }
}
