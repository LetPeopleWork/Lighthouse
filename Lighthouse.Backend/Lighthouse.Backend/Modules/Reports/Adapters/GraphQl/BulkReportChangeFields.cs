using HotChocolate.Resolvers;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>Creating the same report for several units, and deleting several reports.</summary>
    [ExtendObjectType("Mutation")]
    public class BulkReportChangeFields
    {
        [ChecksAccessItself("The right to change is asked for each unit named.")]
        public async Task<BulkCreationPayload> CreateReports(IReadOnlyList<UnitKey> units, NewReportInput report, IResolverContext context)
        {
            if (!context.Service<ILicenseService>().CanUsePremiumFeatures())
            {
                return BulkCreationPayload.Refused(ReportRefusal.NeedsPremium);
            }

            var newReport = ReportChangeFields.NewReportOf(report);
            if (units.Count == 0 || units.Any(unit => unit.Level < LevelId.Team.ToNumber()))
            {
                throw ReportChangeFields.InvalidRequestSaying(IReportBulkCommands.UnitsNamedWrongly);
            }

            var asked = units.Select(unit => new ReportOwner(unit.ToUnitId())).Distinct().ToList();
            if (asked.Count > ReportBulkRun.MostPerRun)
            {
                return BulkCreationPayload.Refused(ReportRefusal.TooMany);
            }

            var outcomes = await context.Service<IReportBulkCommands>().CreateForEach(asked, newReport, ReportChangeFields.LayoutChoiceOf(report.Sections, report.NotesInPdf), RightsOf(context).OwnerWriteAccess());
            return BulkCreationPayload.Of([.. outcomes.Select(outcome => new BulkCreationOutcomeDetails(
                outcome.OwnerLevel,
                outcome.OwnerId,
                outcome.OwnerName,
                outcome.ReportId,
                outcome.Code is null ? null : ReportRefusal.Of(outcome.Code, outcome.EarliestStart)))]);
        }

        [ChecksAccessItself("The right to change is asked for the unit of each report named.")]
        public async Task<BulkRemovalPayload> DeleteReports(IReadOnlyList<int> ids, IResolverContext context)
        {
            if (ids.Count == 0)
            {
                throw ReportChangeFields.InvalidRequestSaying(IReportBulkRemover.NoReportNamed);
            }

            if (ids.Count > ReportBulkRun.MostPerRun)
            {
                return BulkRemovalPayload.Refused(ReportRefusal.TooMany);
            }

            var outcomes = await context.Service<IReportBulkRemover>().RemoveEach(ids, RightsOf(context).OwnerWriteAccess());
            return BulkRemovalPayload.Of([.. outcomes.Select(outcome => new BulkRemovalOutcomeDetails(
                outcome.ReportId,
                outcome.Status == ReportRemovalStatus.Removed,
                outcome.Code is null ? null : ReportRefusalReasons.Of(outcome.Code)))]);
        }

        // Taken from the request's services, because only there has it been said who asks.
        private static IReportCallerRights RightsOf(IResolverContext context)
            => context.RequestServices.GetRequiredService<IReportCallerRights>();
    }
}
