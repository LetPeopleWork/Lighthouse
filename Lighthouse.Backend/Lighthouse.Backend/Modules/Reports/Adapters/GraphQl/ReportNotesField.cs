using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Resolvers;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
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
            var caller = await context.RequestServices.GetRequiredService<IReportCallerRights>().NoteCaller(context.RequestAborted);
            var clock = context.RequestServices.GetRequiredService<ILighthouseClock>();
            var listed = notes.List(new ReportOwner(report.Unit), report.Id, caller);

            // Only a report removed while this request was running gets here, and it must not read as one without notes.
            return listed.Value is { } read
                ? [.. read.Select(note => ReportNoteDetails.Of(note, clock))]
                : throw new GraphQLException(ErrorBuilder.New().SetMessage("No such report.").SetCode(UnitRefusalCodes.NotFound).Build());
        }
    }
}
