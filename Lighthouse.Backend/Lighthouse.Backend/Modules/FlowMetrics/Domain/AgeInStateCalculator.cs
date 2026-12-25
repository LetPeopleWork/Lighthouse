using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Domain
{
    /// <summary>
    /// How old the finished items were when they left each state, as percentiles.
    /// </summary>
    public static class AgeInStateCalculator
    {
        public static IEnumerable<AgeInStatePercentilesDto> ComputeAgeInStatePercentiles(
            IEnumerable<WorkItem> completedItemsInWindow,
            IReadOnlyList<string> doingStatesInOrder,
            IReadOnlyList<int> requestedPercentiles,
            IReadOnlyList<PercentileValue> cycleTimePercentiles,
            TimeZoneInfo zone)
        {
            var items = completedItemsInWindow.Where(item => item.StartedDate.HasValue).ToList();
            if (items.Count == 0 || doingStatesInOrder.Count == 0)
            {
                return [];
            }

            var lastStateIndex = doingStatesInOrder.Count - 1;
            var columns = new List<AgeInStatePercentilesDto>();

            for (var index = 0; index < doingStatesInOrder.Count; index++)
            {
                var state = doingStatesInOrder[index];

                if (index == lastStateIndex)
                {
                    columns.Add(new AgeInStatePercentilesDto(state, CloneCycleTimeColumn(cycleTimePercentiles)));
                    continue;
                }

                var observations = items
                    .Select(item => LastExitCumulativeAge(item, state, zone))
                    .Where(age => age.HasValue)
                    .Select(age => age!.Value)
                    .ToList();

                if (observations.Count > 0)
                {
                    columns.Add(BuildAgeInStatePercentilesDto(state, observations, requestedPercentiles));
                }
            }

            return ClampPercentilesNonDecreasing(columns);
        }

        private static List<PercentileValue> CloneCycleTimeColumn(IReadOnlyList<PercentileValue> cycleTimePercentiles)
        {
            return cycleTimePercentiles
                .Select(percentile => new PercentileValue(percentile.Percentile, percentile.Value))
                .ToList();
        }

        private static int? LastExitCumulativeAge(WorkItem item, string state, TimeZoneInfo zone)
        {
            if (!item.StartedDate.HasValue)
            {
                return null;
            }

            var lastExit = StateHistory.LastExitFrom(item.SyncedTransitions, state);

            return lastExit.HasValue
                ? CumulativeAgeAtExit(item.StartedDate.Value, lastExit.Value, zone)
                : null;
        }

        private static List<AgeInStatePercentilesDto> ClampPercentilesNonDecreasing(
            List<AgeInStatePercentilesDto> orderedPercentilesByState)
        {
            var runningMaxByRank = new Dictionary<int, int>();
            var clamped = new List<AgeInStatePercentilesDto>(orderedPercentilesByState.Count);

            foreach (var statePercentiles in orderedPercentilesByState)
            {
                var clampedPercentiles = statePercentiles.Percentiles
                    .Select(percentile => ClampRank(percentile, runningMaxByRank))
                    .ToList();

                clamped.Add(new AgeInStatePercentilesDto(statePercentiles.State, clampedPercentiles));
            }

            return clamped;
        }

        private static PercentileValue ClampRank(PercentileValue percentile, Dictionary<int, int> runningMaxByRank)
        {
            var runningMax = runningMaxByRank.TryGetValue(percentile.Percentile, out var max) ? max : int.MinValue;
            var clampedValue = Math.Max(percentile.Value, runningMax);
            runningMaxByRank[percentile.Percentile] = clampedValue;

            return new PercentileValue(percentile.Percentile, clampedValue);
        }

        private static AgeInStatePercentilesDto BuildAgeInStatePercentilesDto(string state, List<int> observations, IReadOnlyList<int> requestedPercentiles)
        {
            var percentiles = requestedPercentiles
                .Select(percentile => new PercentileValue(percentile, PercentileCalculator.CalculatePercentile(observations, percentile)))
                .ToList();

            return new AgeInStatePercentilesDto(state, percentiles);
        }

        private static int CumulativeAgeAtExit(DateTime startedDate, DateTime exitedAt, TimeZoneInfo zone)
        {
            return InstanceCalendar.DaysBothEndsCounted(InstanceCalendar.DayOf(startedDate, zone), InstanceCalendar.DayOf(exitedAt, zone));
        }
    }
}
