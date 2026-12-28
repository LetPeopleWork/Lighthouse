using HotChocolate.Types;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The Features of a size chart. Every field is added by the class that answers it.</summary>
    public class FeatureSizesType : ObjectType<FeatureSizesOfRange>
    {
        protected override void Configure(IObjectTypeDescriptor<FeatureSizesOfRange> descriptor)
            => descriptor.Name("FeatureSizes").BindFieldsExplicitly();
    }
}
