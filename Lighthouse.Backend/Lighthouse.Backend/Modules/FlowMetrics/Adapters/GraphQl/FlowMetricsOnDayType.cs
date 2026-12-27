using HotChocolate.Types;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The metrics of a unit on one day. Like the metrics of a range, every field is added by the class that answers it.</summary>
    public class FlowMetricsOnDayType : ObjectType<FlowMetricsOfDay>
    {
        protected override void Configure(IObjectTypeDescriptor<FlowMetricsOfDay> descriptor)
            => descriptor
                .Name("FlowMetricsOnDay")
                .Description("The flow metrics of a unit on one day. A metric that is null does not exist on the level of the unit. An empty list means there was nothing on that day.")
                .BindFieldsExplicitly();
    }
}
