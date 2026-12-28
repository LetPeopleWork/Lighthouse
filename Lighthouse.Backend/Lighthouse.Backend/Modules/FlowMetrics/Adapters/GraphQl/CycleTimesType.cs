using HotChocolate.Types;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The Cycle Times of a unit over a range. Like the metrics around it, every field is added by the class that answers it.</summary>
    public class CycleTimesType : ObjectType<CycleTimesOfDefinition>
    {
        protected override void Configure(IObjectTypeDescriptor<CycleTimesOfDefinition> descriptor)
            => descriptor
                .Name("CycleTimes")
                .Description("One Cycle Time of a unit. When the unit does not have the one asked for, the lists are empty and there is no limit.")
                .BindFieldsExplicitly();
    }
}
