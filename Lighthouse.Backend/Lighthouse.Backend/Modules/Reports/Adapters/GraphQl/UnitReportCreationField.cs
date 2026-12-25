using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [ExtendObjectType("Unit")]
    public class UnitReportCreationField
    {
        // The unit was there when the request began, and may have been deleted since.
        [UnitRead]
        [Cost(10)]
        public ReportCreation GetReportCreation([Parent] UnitId unit, IReportQueries reports)
            => reports.Creation(new ReportOwner(unit)).Value ?? throw UnitReportsField.NoSuchUnit();
    }
}
