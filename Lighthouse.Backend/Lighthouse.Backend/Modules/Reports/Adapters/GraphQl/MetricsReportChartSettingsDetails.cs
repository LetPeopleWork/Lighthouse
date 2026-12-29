using System.Text.Json;
using HotChocolate;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("MetricsReportChartSettings")]
    public sealed record MetricsReportChartSettingsDetails
    {
        public bool? SleLine { get; init; }

        public IReadOnlyList<int>? PercentileLines { get; init; }

        public bool? HideOutliers { get; init; }

        public int? NamedCycleTime { get; init; }

        public string? AgeLinesFrom { get; init; }

        public string? Background { get; init; }

        public string? SizeAgainst { get; init; }

        public IReadOnlyList<string>? States { get; init; }

        public bool? Filtered { get; init; }

        public bool? WipLimitLine { get; init; }

        public bool? TrendLine { get; init; }

        public string? PercentilesOf { get; init; }

        public int? HorizonDays { get; init; }

        public string? Metric { get; init; }

        public static MetricsReportChartSettingsDetails? Of(MetricsReportChartSettings? settings)
            => settings is null ? null : JsonSerializer.SerializeToElement(settings.Members).Deserialize<MetricsReportChartSettingsDetails>(JsonSerializerOptions.Web);
    }
}
