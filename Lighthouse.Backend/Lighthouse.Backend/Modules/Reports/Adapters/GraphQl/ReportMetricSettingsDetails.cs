using HotChocolate;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportMetricSettings")]
    public sealed record ReportMetricSettingsDetails(IReadOnlyList<string> Numbers);
}
