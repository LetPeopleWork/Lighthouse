using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>The item sizes of an installation whose levels were never built, where every item is sized by its own Work Items.</summary>
    public static class ItemSizesWithoutLevels
    {
        public static ItemSizes Read() => new(Mock.Of<IFeatureWorkReader>(), new StructureNotBuilt());
    }
}
