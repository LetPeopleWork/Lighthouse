using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public class ProcessBehaviourType : ObjectType<ProcessBehaviourOfMetric>
    {
        protected override void Configure(IObjectTypeDescriptor<ProcessBehaviourOfMetric> descriptor)
        {
            descriptor.Name("ProcessBehaviour").BindFieldsExplicitly();
            descriptor.Field("status").ResolveWith<ProcessBehaviourType>(_ => StatusOf(default!)).Cost(0);
            descriptor.Field("statusReason").ResolveWith<ProcessBehaviourType>(_ => StatusReasonOf(default!)).Cost(0);
            descriptor.Field("xAxisKind").ResolveWith<ProcessBehaviourType>(_ => XAxisKindOf(default!)).Cost(0);
            descriptor.Field("average").ResolveWith<ProcessBehaviourType>(_ => AverageOf(default!)).Cost(0);
            descriptor.Field("upperNaturalProcessLimit").ResolveWith<ProcessBehaviourType>(_ => UpperNaturalProcessLimitOf(default!)).Cost(0);
            descriptor.Field("lowerNaturalProcessLimit").ResolveWith<ProcessBehaviourType>(_ => LowerNaturalProcessLimitOf(default!)).Cost(0);
            descriptor.Field("baselineConfigured").ResolveWith<ProcessBehaviourType>(_ => BaselineConfiguredOf(default!)).Cost(0);
            descriptor.Field("points").ResolveWith<ProcessBehaviourType>(_ => PointsOf(default!)).Cost(0);
            descriptor.Field("items").ResolveWith<ProcessBehaviourType>(_ => ItemsOf(default!, default!, default!)).Cost(10)
                .Description("One row for each stored item the points name.");
        }

        [SafeToCompress]
        public static BaselineStatus StatusOf([Parent] ProcessBehaviourOfMetric answer) => answer.Chart.Status;

        [SafeToCompress]
        public static string StatusReasonOf([Parent] ProcessBehaviourOfMetric answer) => answer.Chart.StatusReason;

        [SafeToCompress]
        public static XAxisKind XAxisKindOf([Parent] ProcessBehaviourOfMetric answer) => answer.Chart.XAxisKind;

        [SafeToCompress]
        public static int AverageOf([Parent] ProcessBehaviourOfMetric answer) => answer.Chart.Average;

        [SafeToCompress]
        public static int UpperNaturalProcessLimitOf([Parent] ProcessBehaviourOfMetric answer) => answer.Chart.UpperNaturalProcessLimit;

        [SafeToCompress]
        public static int LowerNaturalProcessLimitOf([Parent] ProcessBehaviourOfMetric answer) => answer.Chart.LowerNaturalProcessLimit;

        [SafeToCompress]
        public static bool BaselineConfiguredOf([Parent] ProcessBehaviourOfMetric answer) => answer.Chart.BaselineConfigured;

        [SafeToCompress]
        public static IEnumerable<ProcessBehaviourPoint> PointsOf([Parent] ProcessBehaviourOfMetric answer)
            => answer.Chart.DataPoints.Select(ProcessBehaviourPoint.Of);

        [SafeToCompress]
        public static IReadOnlyList<FlowItem> ItemsOf([Parent] ProcessBehaviourOfMetric answer, MeasuredUnits units, ProcessBehaviourReader reader)
            => reader.ItemsBehind(answer.Range.UnitAmong(units), answer.Metric, answer.Chart, answer.Range.Start, answer.Range.End);
    }
}
