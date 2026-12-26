using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Resolvers;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [ExtendObjectType(typeof(ReportDetails))]
    public class ReportNotesField
    {
        [ChecksAccessItself("The report it sits on was reached through a checked unit.")]
        [Cost(10)]
        public async Task<IReadOnlyList<ReportNoteDetails>> GetNotes(
            [Parent] ReportDetails report,
            IReportNoteQueries notes,
            IResolverContext context)
        {
            var clock = ClockOf(context);
            var caller = await WhoWrites(context);
            var listed = notes.List(new ReportOwner(report.Unit), report.Id, caller);

            // Only a report removed while this request was running gets here, and it must not read as one without notes.
            return listed.Value is { } read
                ? [.. read.Select(note => ReportNoteDetails.Of(note, clock))]
                : throw UnitReportsField.Missing("No such report.");
        }

        // Taken from the request's services, never as a parameter: a query field's parameters come from services of its own,
        // where nobody has said who asks.
        internal static Task<ReportNoteCaller> WhoWrites(IResolverContext context)
            => context.RequestServices.GetRequiredService<IReportNoteCallerSource>().NoteCaller(context.RequestAborted);

        // The schema is also built without a running app, where a parameter of this type would be taken for an argument.
        internal static ILighthouseClock ClockOf(IResolverContext context)
            => context.RequestServices.GetRequiredService<ILighthouseClock>();
    }
}
