using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    /// <summary>One metric a Then &amp; Now report can show: what it freezes for Then, and what it computes for Now.</summary>
    public interface IReportMetric
    {
        string Key { get; }

        bool AppliesTo(LevelRole ownerRole);

        JsonObject CaptureThen(ReportOwner owner, ReportWindow thenWindow);

        MetricRead Read(JsonObject? capturedThen, ReportOwner owner, ReportWindow nowWindow);
    }
}
