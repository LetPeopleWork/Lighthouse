using HotChocolate.Resolvers;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>Adding, changing and removing a note of one unit's report.</summary>
    [ExtendObjectType("Mutation")]
    public class ReportNoteChangeFields
    {
        [UnitWrite]
        public async Task<ReportNotePayload> AddReportNote(
            UnitKey unit, int reportId, string text, IReportOwnerLookup owners, IReportNoteCommands commands, IResolverContext context)
        {
            var clock = ClockOf(context);
            var owner = UnitReportsField.OwnerOf(unit, owners);
            var caller = await ReportNotesField.WhoWrites(context);
            var added = await commands.Add(owner, reportId, caller, text, clock.Now.UtcDateTime);

            return ReportNotePayload.Saved(added, clock);
        }

        [UnitWrite]
        public async Task<ReportNotePayload> EditReportNote(
            UnitKey unit, int reportId, int noteId, string text, IReportOwnerLookup owners, IReportNoteCommands commands, IResolverContext context)
        {
            var clock = ClockOf(context);
            var owner = UnitReportsField.OwnerOf(unit, owners);
            var caller = await ReportNotesField.WhoWrites(context);
            var changed = await commands.Edit(owner, reportId, noteId, caller, text, clock.Now.UtcDateTime);

            return ReportNotePayload.Saved(changed, clock);
        }

        [UnitWrite]
        public async Task<ReportNotePayload> DeleteReportNote(
            UnitKey unit, int reportId, int noteId, IReportOwnerLookup owners, IReportNoteCommands commands, IResolverContext context)
        {
            var owner = UnitReportsField.OwnerOf(unit, owners);

            return ReportNotePayload.Removed(await commands.Delete(owner, reportId, noteId, await ReportNotesField.WhoWrites(context)));
        }

        private static ILighthouseClock ClockOf(IResolverContext context)
            => context.RequestServices.GetRequiredService<ILighthouseClock>();
    }
}
