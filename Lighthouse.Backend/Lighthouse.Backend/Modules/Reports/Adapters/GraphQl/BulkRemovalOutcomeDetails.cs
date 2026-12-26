using HotChocolate;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportRemovalOutcome")]
    public sealed record BulkRemovalOutcomeDetails(int ReportId, bool Removed, ReportRefusalReason? Reason);
}
