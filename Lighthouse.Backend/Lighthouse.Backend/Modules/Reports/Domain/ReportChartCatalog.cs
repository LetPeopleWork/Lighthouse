using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// The charts a report can hold, by the names its row stores, in the order of the Metrics tab. Other versions read the
    /// same rows, so a name never changes. The browser knows how each is drawn.
    /// </summary>
    public static class ReportChartCatalog
    {
        private static readonly LevelRole[] EveryLevel = [LevelRole.Leaf, LevelRole.FeatureLevel];

        private static readonly LevelRole[] UpperLevels = [LevelRole.FeatureLevel];

        private static readonly (string Chart, LevelRole[] Levels)[] Charts =
        [
            ("cycle-time-scatterplot", EveryLevel),
            ("work-item-aging", EveryLevel),
            ("throughput", EveryLevel),
            ("work-in-progress-over-time", EveryLevel),
            ("total-work-item-age-over-time", EveryLevel),
            ("arrivals", EveryLevel),
            ("cumulative-flow", EveryLevel),
            ("load-balance-matrix", EveryLevel),
            ("time-per-state", EveryLevel),
            ("blocked-over-time", EveryLevel),
            ("predictability-score", EveryLevel),
            ("percentiles-over-time", EveryLevel),
            ("within-sle-over-time", EveryLevel),
            ("process-behaviour-over-time", EveryLevel),
            ("throughput-process-behaviour", EveryLevel),
            ("arrivals-process-behaviour", EveryLevel),
            ("work-in-progress-process-behaviour", EveryLevel),
            ("total-work-item-age-process-behaviour", EveryLevel),
            ("cycle-time-process-behaviour", EveryLevel),
            ("feature-size-process-behaviour", UpperLevels),
            ("work-distribution", EveryLevel),
            ("feature-size", EveryLevel),
            ("estimation-vs-cycle-time", EveryLevel),
        ];

        // The settings a chart takes, by the names its row stores. A chart that is not listed takes none.
        private static readonly Dictionary<string, string[]> Settings = new(StringComparer.Ordinal)
        {
            ["cycle-time-scatterplot"] = ["sleLine", "percentileLines", "hideOutliers", "namedCycleTime"],
            ["work-item-aging"] = ["sleLine", "percentileLines", "ageLinesFrom", "background"],
            ["feature-size"] = ["percentileLines", "sizeAgainst", "states"],
            ["throughput"] = ["filtered"],
            ["work-in-progress-over-time"] = ["wipLimitLine"],
            ["cumulative-flow"] = ["trendLine"],
            ["time-per-state"] = ["namedCycleTime"],
            ["predictability-score"] = ["filtered"],
            ["percentiles-over-time"] = ["percentilesOf"],
            ["within-sle-over-time"] = ["horizonDays"],
            ["process-behaviour-over-time"] = ["metric"],
            ["throughput-process-behaviour"] = ["filtered"],
        };

        public static IReadOnlyList<string> SettingsOf(string chart) => Settings.GetValueOrDefault(chart, []);

        public static IReadOnlyList<string> ChartsOn(LevelRole role)
            => [.. Charts.Where(known => known.Levels.Contains(role)).Select(known => known.Chart)];

        public static bool Knows(string chart) => Array.Exists(Charts, known => known.Chart == chart);
    }
}
