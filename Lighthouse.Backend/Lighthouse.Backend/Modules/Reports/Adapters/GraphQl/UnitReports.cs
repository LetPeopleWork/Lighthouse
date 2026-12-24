using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>The reports of one unit, and what the community edition still lets the caller create.</summary>
    public sealed record UnitReports(bool CreationBlockedByCap, int CommunityCap, IReadOnlyList<ReportSummary> Reports);
}
