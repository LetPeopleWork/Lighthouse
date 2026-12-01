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
            return [.. units.AllUnits().Select(unit => new ReportOwnerRow(
                unit is Team ? ReportOwner.Team(unit.Id) : ReportOwner.Portfolio(unit.Id),
                unit.Name,
                unit.DoneItemsCutoffDays))];
        }
    }
}
