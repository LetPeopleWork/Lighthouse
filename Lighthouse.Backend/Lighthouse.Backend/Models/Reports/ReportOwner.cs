namespace Lighthouse.Backend.Models.Reports
{
    public sealed record ReportOwner(ReportOwnerKind Kind, int Id)
    {
        public static ReportOwner Team(int teamId) => new(ReportOwnerKind.Team, teamId);

        public static ReportOwner UpperUnit(int upperUnitId) => new(ReportOwnerKind.Portfolio, upperUnitId);

        public UnitId Unit => StoredUnitKind.UnitOf(Kind, Id);
    }
}
