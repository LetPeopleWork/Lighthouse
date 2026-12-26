using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    /// <summary>One metric a Then &amp; Now report can show: what it freezes for Then, and what it computes for Now.</summary>
    public interface IReportMetric
    {
        string Key { get; }

        /// <summary>Its section, with the numbers a reader may choose from and the ones a new report starts with.</summary>
        OfferedSection Offered { get; }

        bool AppliesTo(LevelRole ownerRole);

        JsonObject CaptureThen(ReportOwner owner, ReportWindow thenWindow);

        MetricRead Read(JsonObject? capturedThen, ReportOwner owner, ReportWindow nowWindow);
    }
}
