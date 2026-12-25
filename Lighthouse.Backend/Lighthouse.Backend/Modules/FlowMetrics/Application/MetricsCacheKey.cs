using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Names a remembered metric after its unit. Units on different levels can carry the same number, so the level is
    /// part of the name; without it one unit would be served the numbers of another. The key and the prefix that drops
    /// a unit's metrics come from here together, so they cannot disagree about whose metric is whose. The prefix ends
    /// in a separator, so dropping unit 1 leaves unit 11 alone.
    /// </summary>
    public static class MetricsCacheKey
    {
        public static string For(UnitId unit, string metric) => $"{PrefixFor(unit)}{metric}";

        public static string PrefixFor(UnitId unit) => $"Level{unit.Level.ToNumber()}_Unit{unit.Number}_";

        /// <summary>
        /// The day a process behaviour question is asked about is part of what makes the answer, because whether a
        /// pinned baseline is still in reach is judged from it. The same dates asked about on two days are two charts.
        /// </summary>
        public static string AsOfSuffix(DateOnly day) => $"_asOf-{day:yyyy-MM-dd}";

        public static string CycleTimeMeasureSuffix(int? definitionId) => definitionId.HasValue ? $"_Def_{definitionId.Value}" : "_Default";

        public static string SelectionCacheSuffix(IReadOnlyList<int>? itemIds)
        {
            if (itemIds is not { Count: > 0 })
            {
                return string.Empty;
            }

            return $"_Selection_{string.Join("-", itemIds.OrderBy(id => id))}";
        }
    }
}
