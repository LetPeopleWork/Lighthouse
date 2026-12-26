using HotChocolate;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportCreationOutcome")]
    public sealed record BulkCreationOutcomeDetails(int Level, int Number, string? UnitName, int? ReportId, ReportRefusal? Refusal);
}
