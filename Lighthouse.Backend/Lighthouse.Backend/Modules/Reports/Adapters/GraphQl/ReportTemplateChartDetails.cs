using HotChocolate;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportTemplateChart")]
    public sealed record ReportTemplateChartDetails(string Key, IReadOnlyList<string> Settings, IReadOnlyList<string> Columns);
}
