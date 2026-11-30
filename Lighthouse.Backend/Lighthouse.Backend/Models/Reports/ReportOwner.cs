using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Models.Reports
{
    public sealed record ReportOwner(ReportOwnerKind Kind, int Id)
    {
        public static ReportOwner Team(int teamId) => new(ReportOwnerKind.Team, teamId);

        public static ReportOwner Portfolio(int portfolioId) => new(ReportOwnerKind.Portfolio, portfolioId);

        public UnitId Unit => new(string.Empty, Id);
    }
}
