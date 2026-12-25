using HotChocolate;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportWindow")]
    public sealed record ReportWindowDetails(DateOnly Start, DateOnly End, int LengthDays)
    {
        public static ReportWindowDetails Of(ReportWindow window) => new(window.Start, window.End, window.LengthDays);
    }
}
