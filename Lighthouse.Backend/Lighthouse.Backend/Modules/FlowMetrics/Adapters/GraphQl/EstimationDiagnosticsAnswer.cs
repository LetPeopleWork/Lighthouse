using HotChocolate;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    [GraphQLName("EstimationDiagnostics")]
    public sealed record EstimationDiagnosticsAnswer(int TotalCount, int MappedCount, int UnmappedCount, int InvalidCount);
}
