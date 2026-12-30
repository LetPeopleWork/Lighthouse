using System.Globalization;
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

        // Which items stand behind a chart that has a list. Charts read the same way share one of these.
        [Flags]
        private enum Items
        {
            Finished = 1,
            InProgressToday = 2,
            InProgressOnAnyDay = 4,
            Started = 8,
            StartedOrFinished = 16,
            Features = 32,
            BlockedToday = 64,
            All = Finished | InProgressToday | InProgressOnAnyDay | Started | StartedOrFinished | Features | BlockedToday,
        }

        private static readonly LevelRole[] LeafLevels = [LevelRole.Leaf];

        private static readonly Dictionary<string, Items> Listed = new(StringComparer.Ordinal)
        {
            ["cycle-time-scatterplot"] = Items.Finished,
            ["throughput"] = Items.Finished,
            ["throughput-process-behaviour"] = Items.Finished,
            ["cycle-time-process-behaviour"] = Items.Finished,
            ["estimation-vs-cycle-time"] = Items.Finished,
            ["work-item-aging"] = Items.InProgressToday,
            ["work-in-progress-over-time"] = Items.InProgressOnAnyDay,
            ["total-work-item-age-over-time"] = Items.InProgressOnAnyDay,
            ["work-in-progress-process-behaviour"] = Items.InProgressOnAnyDay,
            ["total-work-item-age-process-behaviour"] = Items.InProgressOnAnyDay,
            ["arrivals"] = Items.Started,
            ["arrivals-process-behaviour"] = Items.Started,
            ["cumulative-flow"] = Items.StartedOrFinished,
            ["work-distribution"] = Items.StartedOrFinished,
            ["feature-size"] = Items.Features,
            ["feature-size-process-behaviour"] = Items.Features,
            ["blocked-over-time"] = Items.BlockedToday,
        };

        // A column is offered only where it can hold something. Every item of an upper unit is a Feature.
        private static readonly (string Column, Items Of, LevelRole[] Levels)[] Columns =
        [
            ("id", Items.All, EveryLevel),
            ("name", Items.All, EveryLevel),
            ("type", Items.All, EveryLevel),
            ("state", Items.All, EveryLevel),
            ("tags", Items.All, EveryLevel),
            ("parent", Items.All, EveryLevel),
            ("estimate", Items.All, EveryLevel),
            ("startedDate", Items.All, EveryLevel),
            ("closedDate", Items.All & ~(Items.InProgressToday | Items.BlockedToday), EveryLevel),
            ("cycleTime", Items.All & ~(Items.InProgressToday | Items.BlockedToday), EveryLevel),
            ("workItemAge", Items.All & ~Items.Finished, EveryLevel),
            ("sleRisk", Items.InProgressToday, LeafLevels),
            ("blockedSince", Items.InProgressToday | Items.BlockedToday, LeafLevels),
            ("size", Items.All, UpperLevels),
            ("size", Items.Features, LeafLevels),
            ("forecasts", Items.InProgressToday | Items.Features, UpperLevels),
            ("forecasts", Items.Features, LeafLevels),
        ];

        private const string FieldColumnPrefix = "field:";

        /// <summary>The columns a list of this chart can have, additional fields aside; none for a chart without a list.</summary>
        public static IReadOnlyList<string> ColumnsOf(string chart, LevelRole role)
            => Listed.TryGetValue(chart, out var items)
                ? [.. Columns.Where(known => (known.Of & items) != 0 && known.Levels.Contains(role)).Select(known => known.Column)]
                : [];

        /// <summary>Whether a list of this chart can have the column: one of its own, or an additional field by its id.</summary>
        public static bool Offers(string chart, LevelRole role, string column)
        {
            var offered = ColumnsOf(chart, role);
            return offered.Contains(column) || (offered.Count > 0 && NamesAnAdditionalField(column));
        }

        // The id is written one way only, so that one field cannot be named twice.
        private static bool NamesAnAdditionalField(string column)
            => column.StartsWith(FieldColumnPrefix, StringComparison.Ordinal)
                && int.TryParse(column.AsSpan(FieldColumnPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var id)
                && id > 0
                && column == $"{FieldColumnPrefix}{id.ToString(CultureInfo.InvariantCulture)}";

        public static IReadOnlyList<string> SettingsOf(string chart) => Settings.GetValueOrDefault(chart, []);

        public static IReadOnlyList<string> ChartsOn(LevelRole role)
            => [.. Charts.Where(known => known.Levels.Contains(role)).Select(known => known.Chart)];

        public static bool Knows(string chart) => Array.Exists(Charts, known => known.Chart == chart);
    }
}
