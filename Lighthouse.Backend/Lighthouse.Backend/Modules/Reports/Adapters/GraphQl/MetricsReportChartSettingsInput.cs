using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>One object for every chart. Which of its members a chart takes, and with which values, is judged by the server.</summary>
    public sealed record MetricsReportChartSettingsInput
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

        private static readonly JsonSerializerOptions AsStored = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

        /// <summary>The members the caller named, by the names a row stores.</summary>
        internal JsonElement Named() => JsonSerializer.SerializeToElement(this, AsStored);
    }
}
