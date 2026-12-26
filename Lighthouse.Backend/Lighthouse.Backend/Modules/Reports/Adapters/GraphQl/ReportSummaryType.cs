using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>One report in a list.</summary>
    public class ReportSummaryType : ObjectType<ReportSummary>
    {
        protected override void Configure(IObjectTypeDescriptor<ReportSummary> descriptor)
        {
            descriptor.Name("ReportSummary").BindFieldsExplicitly();
            descriptor.Field(report => report.Id);
            descriptor.Field(report => report.Name);
            descriptor.Field(report => report.TemplateKey);
            descriptor.Field(report => report.CreatedOn);
            descriptor.Field(report => report.OwnerLevel).Name("level");
            descriptor.Field(report => report.OwnerId).Name("number");
            // Named in a list across units only; a unit's own list says which unit it is by where it is asked.
            descriptor.Field(report => report.OwnerName).Name("unitName");

            // The value is already read with the report, so it does not count against the limit of one request.
            descriptor.Field("thenRebuildable").ResolveWith<ReportSummaryType>(_ => ThenRebuildableOf(default!)).Cost(0);
        }

        public static bool? ThenRebuildableOf([Parent] ReportSummary report) => report.ThenAndNow?.ThenRebuildable;
    }
}
