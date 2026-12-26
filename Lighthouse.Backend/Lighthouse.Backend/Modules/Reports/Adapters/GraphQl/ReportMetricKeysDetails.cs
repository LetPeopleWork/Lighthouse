using HotChocolate;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportMetricKeys")]
    public sealed record ReportMetricKeysDetails(IReadOnlyList<string> Leaf, IReadOnlyList<string> Upper);
}
