using HotChocolate.Types;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The metrics of a unit over a range. It has no field of its own; every metric is added by the class that answers it.</summary>
    public class FlowMetricsType : ObjectType<FlowMetricsOfRange>
    {
        protected override void Configure(IObjectTypeDescriptor<FlowMetricsOfRange> descriptor)
            => descriptor
                .Name("FlowMetrics")
                .Description("The flow metrics of a unit from one day to another, both included. A metric that is null does not exist on the level of the unit. An empty list means there is nothing in the range.")
                .BindFieldsExplicitly();
    }
}
