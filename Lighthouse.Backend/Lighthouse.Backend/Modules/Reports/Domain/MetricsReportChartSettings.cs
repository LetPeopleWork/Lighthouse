using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// What one section's chart is set to show, by the names its row stores: only settings the chart has, each with a value
    /// from its closed list. What is not set is drawn as the Metrics tab starts.
    /// </summary>
    public sealed class MetricsReportChartSettings
    {
        private static readonly string[] Percentiles = ["50", "70", "85", "95"];

        private static readonly string[] States = ["to-do", "doing", "done"];

        private const string MetricMember = "metric";

        // The one measure that counts Features, which a unit of the lowest level does not have.
        private const string FeatureSizeMetric = "feature-size";

        private static readonly string[] Metrics = ["throughput", "work-item-age", "work-in-progress", "cycle-time", "arrivals", FeatureSizeMetric];

        private static readonly string[] MeasuresOfPercentiles = ["work-item-age", "cycle-time-30", "cycle-time-60", "cycle-time-90"];

        private static readonly int[] HorizonsInDays = [30, 60, 90];

        private static readonly Dictionary<string, Func<JsonElement, string?>> Refusals = new(StringComparer.Ordinal)
        {
            ["sleLine"] = OnOrOff,
            ["percentileLines"] = SomePercentiles,
            ["hideOutliers"] = OnOrOff,
            ["namedCycleTime"] = AnId,
            ["ageLinesFrom"] = value => OneOf(value, "cycle-time", "work-item-age"),
            ["background"] = value => OneOf(value, "off", "pace-percentiles"),
            ["sizeAgainst"] = value => OneOf(value, "estimate", "cycle-time", "closed-date"),
            ["states"] = SomeStates,
            ["filtered"] = OnOrOff,
            ["wipLimitLine"] = OnOrOff,
            ["trendLine"] = OnOrOff,
            ["percentilesOf"] = value => OneOf(value, MeasuresOfPercentiles),
            ["horizonDays"] = AHorizon,
            [MetricMember] = value => OneOf(value, Metrics),
        };

        private readonly Dictionary<string, JsonElement> members;

        private MetricsReportChartSettings(Dictionary<string, JsonElement> members) => this.members = members;

        public IReadOnlyDictionary<string, JsonElement> Members => members;

        /// <summary>The settings asked for a chart, or why the first one that cannot be drawn is refused.</summary>
        public static ReportOutcome<MetricsReportChartSettings> For(string chart, JsonElement asked)
        {
            var taken = ReportChartCatalog.SettingsOf(chart);
            var accepted = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            foreach (var member in asked.EnumerateObject())
            {
                var refusal = taken.Contains(member.Name) ? Refusals[member.Name](member.Value) : ReportRefusalCodes.SettingNotOnThisChart;
                if (refusal is not null)
                {
                    return ReportOutcome<MetricsReportChartSettings>.Refused(refusal);
                }

                accepted[member.Name] = member.Value;
            }

            return ReportOutcome<MetricsReportChartSettings>.Done(new MetricsReportChartSettings(accepted));
        }

        /// <summary>Why a unit of this level cannot be set to these, or null when it can.</summary>
        public string? RefusalOn(LevelRole role)
            => role == LevelRole.Leaf && members.TryGetValue(MetricMember, out var metric) && metric.ValueEquals(FeatureSizeMetric)
                ? ReportRefusalCodes.UnknownSelection
                : null;

        /// <summary>What this version can read of a section's stored settings, or null when that is nothing.</summary>
        public static MetricsReportChartSettings? Read(string chart, JsonElement stored)
        {
            var taken = ReportChartCatalog.SettingsOf(chart);
            var readable = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            foreach (var member in stored.EnumerateObject().Where(member => taken.Contains(member.Name) && Refusals[member.Name](member.Value) is null))
            {
                readable[member.Name] = member.Value;
            }

            return readable.Count == 0 ? null : new MetricsReportChartSettings(readable);
        }

        /// <summary>
        /// Puts these settings in the place of those this version can read there. A value or a setting it cannot read stays,
        /// because the caller could not have named it.
        /// </summary>
        public void WriteInto(string chart, JsonObject stored)
        {
            foreach (var name in Read(chart, JsonSerializer.SerializeToElement(stored))?.members.Keys.ToList() ?? [])
            {
                stored.Remove(name);
            }

            foreach (var (name, value) in members)
            {
                stored[name] = JsonSerializer.SerializeToNode(value);
            }
        }

        private static string? OnOrOff(JsonElement value)
            => value.ValueKind is JsonValueKind.True or JsonValueKind.False ? null : ReportRefusalCodes.UnknownSelection;

        private static string? AnId(JsonElement value)
            => value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var id) && id > 0 ? null : ReportRefusalCodes.UnknownSelection;

        private static string? OneOf(JsonElement value, params string[] words)
            => value.ValueKind == JsonValueKind.String && words.Contains(value.GetString()) ? null : ReportRefusalCodes.UnknownSelection;

        private static string? AHorizon(JsonElement value)
            => value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var days) && HorizonsInDays.Contains(days) ? null : ReportRefusalCodes.UnknownSelection;

        // Each at most once, so that a list is never longer than what there is to pick from.
        private static string? SomePercentiles(JsonElement value)
            => value.ValueKind == JsonValueKind.Array && EachOnceFrom(Percentiles, [.. value.EnumerateArray().Select(one => one.GetRawText())])
                ? null
                : ReportRefusalCodes.PercentileOutOfBounds;

        private static string? SomeStates(JsonElement value)
        {
            if (value.ValueKind != JsonValueKind.Array)
            {
                return ReportRefusalCodes.UnknownSelection;
            }

            if (value.GetArrayLength() == 0)
            {
                return ReportRefusalCodes.NothingSelected;
            }

            var named = value.EnumerateArray().Select(one => one.ValueKind == JsonValueKind.String ? one.GetString()! : "").ToList();
            return EachOnceFrom(States, named) ? null : ReportRefusalCodes.UnknownSelection;
        }

        private static bool EachOnceFrom(string[] known, List<string> named)
            => named.TrueForAll(known.Contains) && named.Distinct(StringComparer.Ordinal).Count() == named.Count;
    }
}
