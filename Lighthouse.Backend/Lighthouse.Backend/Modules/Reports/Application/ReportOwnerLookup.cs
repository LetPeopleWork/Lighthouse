using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    public class ReportOwnerLookup(IUnitReader units) : IReportOwnerLookup
    {
        public ReportOwnerFacts? Find(ReportOwner owner)
        {
            var unit = owner.Unit;
            WorkTrackingSystemOptionsOwner? found = unit.Role == LevelRole.Leaf ? units.FindTeam(unit.Number) : units.FindPortfolio(unit.Number);
            return found is null ? null : new ReportOwnerFacts(found.Name, found.DoneItemsCutoffDays);
        }

        public IReadOnlyList<ReportOwnerRow> All()
        {
            return [.. units.AllUnitNamesAndCutoffs().Select(unit => new ReportOwnerRow(
                unit.Unit.IsTeam ? ReportOwner.Team(unit.Unit.Number) : ReportOwner.Portfolio(unit.Unit.Number),
                unit.Name,
                unit.DoneItemsCutoffDays))];
        }
    }
}
