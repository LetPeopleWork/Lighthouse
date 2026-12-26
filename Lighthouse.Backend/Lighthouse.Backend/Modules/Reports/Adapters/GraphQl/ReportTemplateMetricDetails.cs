using HotChocolate;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportTemplateMetric")]
    public sealed record ReportTemplateMetricDetails(string Key, IReadOnlyList<string> Numbers, IReadOnlyList<string> StartingNumbers)
    {
        public static ReportTemplateMetricDetails Of(OfferedSection offered) => new(offered.Id, offered.Numbers, offered.StartingNumbers);
    }
}
