using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Domain
{
    /// <summary>
    /// How a number of one period compares with the same number of the period before.
    /// </summary>
    public static class PeriodComparison
    {
        public static ThroughputInfoDto BuildThroughputInfoDto(
            int currentTotal,
            int previousTotal,
            int periodDays,
            DateTime currentStart,
            DateTime currentEnd,
            DateTime previousStart,
            DateTime previousEnd)
        {
            var direction = DetermineIntCountDirection(currentTotal, previousTotal);
            var dailyAverage = Math.Round((double)currentTotal / periodDays, 1);

            var currentLabel = $"{currentStart:yyyy-MM-dd} – {currentEnd:yyyy-MM-dd}";
            var previousLabel = $"{previousStart:yyyy-MM-dd} – {previousEnd:yyyy-MM-dd}";
            var percentageDelta = ComputePercentageDelta(currentTotal, previousTotal);

            var comparison = new InfoWidgetComparisonDto(
                direction,
                "Total Throughput",
                currentLabel,
                currentTotal.ToString(),
                previousLabel,
                previousTotal.ToString(),
                percentageDelta,
                null);

            return new ThroughputInfoDto(currentTotal, dailyAverage, comparison);
        }

        public static ArrivalsInfoDto BuildArrivalsInfoDto(
            int currentTotal,
            int previousTotal,
            int periodDays,
            DateTime currentStart,
            DateTime currentEnd,
            DateTime previousStart,
            DateTime previousEnd)
        {
            var direction = DetermineIntCountDirection(currentTotal, previousTotal);
            var dailyAverage = Math.Round((double)currentTotal / periodDays, 1);

            var currentLabel = $"{currentStart:yyyy-MM-dd} – {currentEnd:yyyy-MM-dd}";
            var previousLabel = $"{previousStart:yyyy-MM-dd} – {previousEnd:yyyy-MM-dd}";
            var percentageDelta = ComputePercentageDelta(currentTotal, previousTotal);

            var comparison = new InfoWidgetComparisonDto(
                direction,
                "Total Arrivals",
                currentLabel,
                currentTotal.ToString(),
                previousLabel,
                previousTotal.ToString(),
                percentageDelta,
                null);

            return new ArrivalsInfoDto(currentTotal, dailyAverage, comparison);
        }

        private static string DetermineIntCountDirection(int current, int previous)
        {
            if (previous == 0)
            {
                return current == 0 ? "flat" : "up";
            }
            if (current > previous) return "up";
            if (current < previous) return "down";
            return "flat";
        }

        public static WipOverviewInfoDto BuildWipOverviewInfoDto(
            int currentCount, int previousCount, DateTime asOfDate, DateTime previousDate)
        {
            var direction = DetermineIntCountDirection(currentCount, previousCount);
            var percentageDelta = ComputePercentageDelta(currentCount, previousCount);
            var comparison = new InfoWidgetComparisonDto(
                direction, "WIP", $"{asOfDate:yyyy-MM-dd}", currentCount.ToString(),
                $"{previousDate:yyyy-MM-dd}", previousCount.ToString(), percentageDelta, null);
            return new WipOverviewInfoDto(currentCount, comparison);
        }

        public static FeaturesWorkedOnInfoDto BuildFeaturesWorkedOnInfoDto(
            int currentCount, int previousCount, DateTime asOfDate, DateTime previousDate)
        {
            var direction = DetermineIntCountDirection(currentCount, previousCount);
            var percentageDelta = ComputePercentageDelta(currentCount, previousCount);
            var comparison = new InfoWidgetComparisonDto(
                direction, "Features Being Worked On", $"{asOfDate:yyyy-MM-dd}", currentCount.ToString(),
                $"{previousDate:yyyy-MM-dd}", previousCount.ToString(), percentageDelta, null);
            return new FeaturesWorkedOnInfoDto(currentCount, comparison);
        }

        public static TotalWorkItemAgeInfoDto BuildTotalWorkItemAgeInfoDto(
            int currentAge, int previousAge, DateTime asOfDate, DateTime previousDate)
        {
            var direction = DetermineIntCountDirection(currentAge, previousAge);
            var percentageDelta = ComputePercentageDelta(currentAge, previousAge);
            var comparison = new InfoWidgetComparisonDto(
                direction, "Total Work Item Age", $"{asOfDate:yyyy-MM-dd}", currentAge.ToString(),
                $"{previousDate:yyyy-MM-dd}", previousAge.ToString(), percentageDelta, null);
            return new TotalWorkItemAgeInfoDto(currentAge, comparison);
        }

        public static PredictabilityScoreInfoDto BuildPredictabilityScoreInfoDto(
            double currentScore, double previousScore,
            DateTime currentStart, DateTime currentEnd,
            DateTime previousStart, DateTime previousEnd)
        {
            var currentPct = (int)Math.Round(currentScore * 100);
            var previousPct = (int)Math.Round(previousScore * 100);
            string direction;
            if (Math.Abs(currentPct - previousPct) <= 5) direction = "flat";
            else if (currentPct > previousPct) direction = "up";
            else direction = "down";

            var currentLabel = $"{currentStart:yyyy-MM-dd} – {currentEnd:yyyy-MM-dd}";
            var previousLabel = $"{previousStart:yyyy-MM-dd} – {previousEnd:yyyy-MM-dd}";
            var percentageDelta = $"{(currentPct - previousPct):+#;-#;0}pp";

            var comparison = new InfoWidgetComparisonDto(
                direction, "Predictability Score", currentLabel, $"{currentPct}%",
                previousLabel, $"{previousPct}%", percentageDelta, null);
            return new PredictabilityScoreInfoDto(currentScore, comparison);
        }

        public static CycleTimePercentilesInfoDto BuildCycleTimePercentilesInfoDto(
            List<PercentileValue> currentPercentiles,
            List<PercentileValue> previousPercentiles,
            DateTime currentStart, DateTime currentEnd,
            DateTime previousStart, DateTime previousEnd)
        {
            var comparison = ComparePercentiles(
                "Cycle Time Percentiles", currentPercentiles, previousPercentiles,
                currentStart, currentEnd, previousStart, previousEnd);

            return new CycleTimePercentilesInfoDto(ToPercentileDtos(currentPercentiles), comparison);
        }

        private static string? ComputePercentageDelta(int current, int previous)
        {
            if (previous == 0) return null;
            var delta = (double)(current - previous) / previous * 100;
            var sign = delta >= 0 ? "+" : "";
            return $"{sign}{delta:F1}%";
        }

        public static FeatureSizePercentilesInfoDto BuildFeatureSizePercentilesInfoDto(
            List<PercentileValue> currentPercentiles,
            List<PercentileValue> previousPercentiles,
            DateTime currentStart, DateTime currentEnd,
            DateTime previousStart, DateTime previousEnd)
        {
            var comparison = ComparePercentiles(
                "Feature Size Percentiles", currentPercentiles, previousPercentiles,
                currentStart, currentEnd, previousStart, previousEnd);

            return new FeatureSizePercentilesInfoDto(ToPercentileDtos(currentPercentiles), comparison);
        }

        private static PercentileValueDto[] ToPercentileDtos(List<PercentileValue> percentiles)
            => percentiles.Select(p => new PercentileValueDto(p.Percentile, p.Value)).ToArray();

        private static InfoWidgetComparisonDto ComparePercentiles(
            string metricLabel,
            List<PercentileValue> currentPercentiles,
            List<PercentileValue> previousPercentiles,
            DateTime currentStart, DateTime currentEnd,
            DateTime previousStart, DateTime previousEnd)
        {
            // An empty current period has no trend to report: its median would read as 0 and pass for an improvement.
            if (currentPercentiles.Count == 0)
            {
                return new InfoWidgetComparisonDto("none", metricLabel, null, null, null, null, null, null);
            }

            var detailRows = currentPercentiles
                .Select(cp =>
                {
                    var pp = previousPercentiles.FirstOrDefault(p => p.Percentile == cp.Percentile);
                    return new TrendDetailRowDto(
                        $"{cp.Percentile}th",
                        cp.Value.ToString(),
                        pp?.Value.ToString() ?? "–");
                })
                .ToArray();

            var currentMedian = currentPercentiles.FirstOrDefault(p => p.Percentile == 50)?.Value ?? 0;
            var previousMedian = previousPercentiles.FirstOrDefault(p => p.Percentile == 50)?.Value ?? 0;
            // Nothing before means there is no median to have risen from.
            var direction = previousPercentiles.Count == 0 ? "none" : DetermineIntCountDirection(currentMedian, previousMedian);

            var currentLabel = $"{currentStart:yyyy-MM-dd} – {currentEnd:yyyy-MM-dd}";
            var previousLabel = $"{previousStart:yyyy-MM-dd} – {previousEnd:yyyy-MM-dd}";

            return new InfoWidgetComparisonDto(
                direction, metricLabel, currentLabel, null, previousLabel, null, null, detailRows);
        }
    }
}
