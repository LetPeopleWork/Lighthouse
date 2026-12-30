using HotChocolate.CostAnalysis.Types;
using HotChocolate.Resolvers;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>The page of all reports: what there is to read, and where one may be created.</summary>
    [ExtendObjectType("Query")]
    public class ReportsAcrossUnitsFields
    {
        [ChecksAccessItself("Lists only the reports of units the caller may read.")]
        [Cost(10)]
        public async Task<IReadOnlyList<ReportSummary>> GetReports(IReportQueries queries, IResolverContext context)
            => queries.ListAcross(await ReadableOwners(context)).Value!.Reports;

        [ChecksAccessItself("Offers only the units the caller may read.")]
        [Cost(10)]
        public async Task<ReportCreationOptionsDetails> GetReportCreationOptions(IReportQueries queries, IResolverContext context)
            => ReportCreationOptionsDetails.Of(queries.CreationOptions(await ReadableOwners(context)).Value!, queries.OfferedSections, queries.ChartKeys);

        // Taken from the request's services, because only there has it been said who asks.
        private static Task<IReadOnlyCollection<ReportOwner>> ReadableOwners(IResolverContext context)
            => context.RequestServices.GetRequiredService<IReportCallerRights>().ReadableOwners(context.RequestAborted);
    }
}
