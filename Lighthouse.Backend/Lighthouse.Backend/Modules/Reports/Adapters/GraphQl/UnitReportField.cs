using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [ExtendObjectType("Unit")]
    public class UnitReportField
    {
        [UnitRead]
        [Cost(10)]
        public ReportPayload GetReport([Parent] UnitId unit, int id, IReportQueries reports)
        {
            var owner = new ReportOwner(unit);
            return ReportPayload.Of(reports.Get(owner, id), owner, reports);
        }
    }
}
