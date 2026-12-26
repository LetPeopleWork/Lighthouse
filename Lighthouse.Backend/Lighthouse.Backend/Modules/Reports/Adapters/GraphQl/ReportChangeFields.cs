using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>Creating, editing and deleting a report of one unit.</summary>
    [ExtendObjectType("Mutation")]
    public class ReportChangeFields
    {
        private const string InvalidRequest = "invalid-request";

        [UnitWrite]
        public async Task<ReportPayload> CreateReport(UnitKey unit, NewReportInput report, IReportOwnerLookup owners, IReportCommands commands, IReportQueries queries)
        {
            var owner = OwnerOf(unit, owners);
            var thenAndNow = report.ThenAndNow is { } windows ? new NewThenAndNow(windows.ThenEndDate, windows.ThenLengthDays, windows.NowLengthDays) : null;
            if (NewReportFactory.Of(report.TemplateKey, report.Name, report.ShownMetricKeys, thenAndNow) is not { } newReport)
            {
                throw new GraphQLException(ErrorBuilder.New().SetMessage(NewReportFactory.ThenAndNowIncomplete).SetCode(InvalidRequest).Build());
            }

            return Answer(await commands.Create(owner, newReport), owner, queries);
        }

        [UnitWrite]
        public async Task<ReportPayload> EditReport(UnitKey unit, int id, ReportEditInput edit, IReportOwnerLookup owners, IReportCommands commands, IReportQueries queries)
        {
            var owner = OwnerOf(unit, owners);
            var change = new ReportEdit(edit.Name, edit.ShownMetricKeys, edit.ConcurrencyToken, edit.ThenAndNow?.NowLengthDays);

            return await UnlessChangedMeanwhile(
                async () => Answer(await commands.Edit(owner, id, change), owner, queries),
                ReportPayload.Refused(ReportRefusal.ChangedMeanwhile));
        }

        [UnitWrite]
        public async Task<DeleteReportPayload> DeleteReport(UnitKey unit, int id, IReportOwnerLookup owners, IReportCommands commands)
        {
            var owner = OwnerOf(unit, owners);

            return await UnlessChangedMeanwhile(
                async () => new DeleteReportPayload(await commands.Delete(owner, id) == ReportOutcomeStatus.Done ? null : ReportRefusal.NotFound),
                new DeleteReportPayload(ReportRefusal.ChangedMeanwhile));
        }

        // Asked before the change, so that a missing unit is not mistaken for a missing report.
        internal static ReportOwner OwnerOf(UnitKey unit, IReportOwnerLookup owners)
        {
            var owner = new ReportOwner(unit.ToUnitId());
            return owners.Find(owner) is null ? throw UnitReportsField.NoSuchUnit() : owner;
        }

        private static ReportPayload Answer(ReportOutcome<ReportRead> outcome, ReportOwner owner, IReportQueries queries)
        {
            var earliestStart = ReportRefusalCodes.NamesEarliestStart(outcome.Code) ? queries.Templates(owner).Value?.EarliestStart : null;
            return ReportPayload.Of(outcome, owner.Unit, earliestStart);
        }

        private static async Task<T> UnlessChangedMeanwhile<T>(Func<Task<T>> change, T changedMeanwhile)
        {
            try
            {
                return await change();
            }
            catch (DbUpdateConcurrencyException)
            {
                return changedMeanwhile;
            }
        }
    }
}
