using HotChocolate;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportCreationUnit")]
    public sealed record ReportCreationUnitDetails(int Level, int Number, string Name, DateOnly? EarliestStart);
}
