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
            if (NewReportDraft.Of(report.TemplateKey, report.Name, report.ShownMetricKeys, thenAndNow) is not { } draft)
            {
                throw new GraphQLException(ErrorBuilder.New().SetMessage(NewReportDraft.ThenAndNowIncomplete).SetCode(InvalidRequest).Build());
            }

            return Answer(await commands.Create(owner, draft), owner, queries);
        }

        [UnitWrite]
        public async Task<ReportPayload> EditReport(UnitKey unit, int id, ReportEditInput edit, IReportOwnerLookup owners, IReportCommands commands, IReportQueries queries)
        {
            var owner = OwnerOf(unit, owners);
            var change = new ReportEdit(edit.Name, edit.ShownMetricKeys, edit.ConcurrencyToken, edit.ThenAndNow?.NowLengthDays);

            return await UnlessChangedMeanwhile(
                async () => Answer(await commands.Edit(owner, id, change), owner, queries),
                ReportPayload.Refused(new ReportRefusal(ReportRefusalReason.ChangedMeanwhile, null)));
        }

        [UnitWrite]
        public async Task<DeleteReportPayload> DeleteReport(UnitKey unit, int id, IReportOwnerLookup owners, IReportCommands commands)
        {
            var owner = OwnerOf(unit, owners);

            return await UnlessChangedMeanwhile(
                async () => new DeleteReportPayload(await commands.Delete(owner, id) == ReportOutcomeStatus.Done ? null : ReportRefusal.Of(null, null)),
                new DeleteReportPayload(new ReportRefusal(ReportRefusalReason.ChangedMeanwhile, null)));
        }

        // Asked before the change, so that a missing unit is not mistaken for a missing report.
        private static ReportOwner OwnerOf(UnitKey unit, IReportOwnerLookup owners)
        {
            var owner = new ReportOwner(unit.ToUnitId());
            return owners.Find(owner) is null ? throw UnitReportsField.NoSuchUnit() : owner;
        }

        private static ReportPayload Answer(ReportOutcome<ReportRead> outcome, ReportOwner owner, IReportQueries queries)
        {
            var earliestStart = ReportRefusalCodes.NamesEarliestStart(outcome.Code) ? queries.Templates(owner).Value?.EarliestStart : null;
            return ReportPayload.Of(outcome, earliestStart);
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
