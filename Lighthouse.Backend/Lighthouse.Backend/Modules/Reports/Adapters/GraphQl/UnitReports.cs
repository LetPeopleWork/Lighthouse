using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>The reports of one unit.</summary>
    public sealed record UnitReports(IReadOnlyList<ReportSummary> Reports);
}
