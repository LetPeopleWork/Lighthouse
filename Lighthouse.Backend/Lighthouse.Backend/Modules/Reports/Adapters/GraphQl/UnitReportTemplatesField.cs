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
    public class UnitReportTemplatesField
    {
        // The unit was there when the request began, and may have been deleted since.
        [UnitRead]
        [Cost(10)]
        public ReportTemplatesDetails GetReportTemplates([Parent] UnitId unit, IReportQueries reports)
            => reports.Templates(new ReportOwner(unit)).Value is { } read ? ReportTemplatesDetails.Of(read, reports.OfferedSections, templateKey => reports.ChartKeys(templateKey, unit.Role), unit.Role) : throw UnitReportsField.NoSuchUnit();
    }
}
