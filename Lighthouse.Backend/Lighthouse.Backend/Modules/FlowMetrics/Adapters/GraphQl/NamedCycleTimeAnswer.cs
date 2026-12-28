using HotChocolate;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>What an item took by one Cycle Time the unit defined itself, and when it reached the end state of that one.</summary>
    [GraphQLName("NamedCycleTime")]
    public sealed record NamedCycleTimeAnswer(int DefinitionId, int Days, DateTimeOffset EndDate);
}
