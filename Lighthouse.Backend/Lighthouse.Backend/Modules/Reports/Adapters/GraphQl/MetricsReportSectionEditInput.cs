using HotChocolate;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>A section of the report by its id, or a new one, which has none yet. What is not named stays; a list named as null is removed.</summary>
    public sealed record MetricsReportSectionEditInput(string? Id, string Chart, string? Title = null, MetricsReportChartSettingsInput? Settings = null, bool? ShowChart = null, Optional<MetricsReportListInput?> List = default);
}
