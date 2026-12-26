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
            var owner = ReportChangeFields.OwnerOf(unit, owners);
            var caller = await WhoWrites(context);
            var added = await commands.Add(owner, reportId, caller, text, clock.Now.UtcDateTime);

            return ReportNotePayload.Saved(AsSeenBy(caller, added, owner, reportId, context), clock);
        }

        [UnitWrite]
        public async Task<ReportNotePayload> EditReportNote(
            UnitKey unit, int reportId, int noteId, string text, IReportOwnerLookup owners, IReportNoteCommands commands, IResolverContext context)
        {
            var clock = ClockOf(context);
            var owner = ReportChangeFields.OwnerOf(unit, owners);
            var caller = await WhoWrites(context);
            var changed = await commands.Edit(owner, reportId, noteId, caller, text, clock.Now.UtcDateTime);

            return ReportNotePayload.Saved(AsSeenBy(caller, changed, owner, reportId, context), clock);
        }

        [UnitWrite]
        public async Task<ReportNotePayload> DeleteReportNote(
            UnitKey unit, int reportId, int noteId, IReportOwnerLookup owners, IReportNoteCommands commands, IResolverContext context)
        {
            var owner = ReportChangeFields.OwnerOf(unit, owners);

            return ReportNotePayload.Removed(await commands.Delete(owner, reportId, noteId, await WhoWrites(context)));
        }

        // A saved note comes back without saying what its writer may do with it, so it is read again as they see it.
        private static ReportOutcome<ReportNoteRead> AsSeenBy(
            ReportNoteCaller caller, ReportOutcome<ReportNoteRead> saved, ReportOwner owner, int reportId, IResolverContext context)
        {
            if (saved.Value is not { } note)
            {
                return saved;
            }

            var listed = context.RequestServices.GetRequiredService<IReportNoteQueries>().List(owner, reportId, caller);
            return listed.Value?.SingleOrDefault(read => read.Id == note.Id) is { } seen
                ? ReportOutcome<ReportNoteRead>.Done(seen)
                : saved;
        }

        private static ILighthouseClock ClockOf(IResolverContext context)
            => context.RequestServices.GetRequiredService<ILighthouseClock>();

        private static Task<ReportNoteCaller> WhoWrites(IResolverContext context)
            => context.RequestServices.GetRequiredService<IReportCallerRights>().NoteCaller(context.RequestAborted);
    }
}
