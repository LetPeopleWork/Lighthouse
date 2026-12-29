using System.Text.Json;
using HotChocolate;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("MetricsReportChartSettings")]
    public sealed record MetricsReportChartSettingsDetails(
        bool? SleLine,
        IReadOnlyList<int>? PercentileLines,
        bool? HideOutliers,
        int? NamedCycleTime,
        string? AgeLinesFrom,
        string? Background,
        string? SizeAgainst,
        IReadOnlyList<string>? States)
    {
        public static MetricsReportChartSettingsDetails? Of(MetricsReportChartSettings? settings)
            => settings is null ? null : JsonSerializer.SerializeToElement(settings.Members).Deserialize<MetricsReportChartSettingsDetails>(JsonSerializerOptions.Web);
    }
}
