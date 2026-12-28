using HotChocolate;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    [GraphQLName("BlockedCount")]
    public sealed record BlockedCountOfDay(DateOnly RecordedAt, int BlockedCount);
}
