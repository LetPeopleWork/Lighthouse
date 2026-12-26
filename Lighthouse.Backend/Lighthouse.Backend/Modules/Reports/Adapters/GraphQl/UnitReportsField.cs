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
    public class UnitReportsField
    {
        [UnitRead]
        [Cost(10)]
        public UnitReports GetReports([Parent] UnitId unit, IReportQueries reports)
        {
            // The unit was there when the request began, and may have been deleted since.
            if (reports.List(new ReportOwner(unit)).Value is not { } list)
            {
                throw NoSuchUnit();
            }

            return new UnitReports(list.Reports);
        }

        // Asked before a change, so that a missing unit is not mistaken for a missing report.
        internal static ReportOwner OwnerOf(UnitKey unit, IReportOwnerLookup owners)
        {
            var owner = new ReportOwner(unit.ToUnitId());
            return owners.Find(owner) is null ? throw NoSuchUnit() : owner;
        }

        internal static GraphQLException Missing(string message)
            => new(ErrorBuilder.New().SetMessage(message).SetCode(UnitRefusalCodes.NotFound).Build());

        internal static GraphQLException NoSuchUnit() => Missing("No such unit.");
    }
}
