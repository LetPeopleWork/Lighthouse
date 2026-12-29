using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("Report")]
    public sealed record ReportDetails(
        int Id,
        string Name,
        string TemplateKey,
        DateOnly CreatedOn,
        Guid ConcurrencyToken,
        IReadOnlyList<string> ShownMetricKeys,
        ThenAndNowDetails? ThenAndNow,
        [property: GraphQLIgnore] UnitId Unit,
        [property: GraphQLIgnore] Lazy<ReportLayout> Layout)
    {
        /// <summary>Every section in the report's order, hidden ones too.</summary>
        public IReadOnlyList<ReportSectionDetails> GetSections() => [.. Layout.Value.Sections.Select(ReportSectionDetails.Of)];

        /// <summary>The days and charts of a metrics report; null for every other type.</summary>
        public MetricsReportDetails? GetMetrics() => Layout.Value.Metrics is { } content ? MetricsReportDetails.Of(content) : null;

#pragma warning disable CS8524 // Every named choice has an arm, so a new one fails the build; an int cast outside the enum is not a choice.
        public ReportNotesInPdf GetNotesInPdf() => Layout.Value.NotesInPdf switch
        {
            ReportNotesChoice.WithNames => ReportNotesInPdf.WithNames,
            ReportNotesChoice.WithoutNames => ReportNotesInPdf.WithoutNames,
            ReportNotesChoice.None => ReportNotesInPdf.None,
        };
#pragma warning restore CS8524

        public static ReportDetails Of(ReportRead read, UnitId unit, Lazy<ReportLayout> layout)
            => new(
                read.Id,
                read.Name,
                read.TemplateKey,
                read.CreatedOn,
                read.ConcurrencyToken,
                read.ShownMetricKeys,
                read.ThenAndNow is { } thenAndNow ? ThenAndNowDetails.Of(thenAndNow) : null,
                unit,
                layout);
    }
}
