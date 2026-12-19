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
            Unit? found = unit.Role == LevelRole.Leaf ? units.FindTeam(unit.Number) : units.FindUpperUnit(unit.Number);
            return found is null ? null : new ReportOwnerFacts(found.Name, found.DoneItemsCutoffDays);
        }

        public ReportOwner UpperUnitNumbered(int number)
            => new(units.FindUpperUnit(number) is { } found ? UnitId.Of(found) : UnitId.ForPortfolio(number));

        public ReportOwner? OnLevel(LevelId level, int number)
        {
            var unit = new UnitId(level, number);
            return units.Exists(unit) ? new ReportOwner(unit) : null;
        }

        public IReadOnlyList<ReportOwnerRow> All()
        {
            return [.. units.AllUnitNamesAndCutoffs().Select(unit => new ReportOwnerRow(
                new ReportOwner(unit.Unit),
                unit.Name,
                unit.DoneItemsCutoffDays))];
        }
    }
}
