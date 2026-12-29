using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>One object for every chart. Which of its members a chart takes, and with which values, is judged by the server.</summary>
    public sealed record MetricsReportChartSettingsInput(
        bool? SleLine,
        IReadOnlyList<int>? PercentileLines,
        bool? HideOutliers,
        int? NamedCycleTime,
        string? AgeLinesFrom,
        string? Background,
        string? SizeAgainst,
        IReadOnlyList<string>? States)
    {
        private static readonly JsonSerializerOptions AsStored = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

        /// <summary>The members the caller named, by the names a row stores.</summary>
        internal JsonElement Named() => JsonSerializer.SerializeToElement(this, AsStored);
    }
}
