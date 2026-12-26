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
            var comparison = CompareCounts(
                "Total Throughput", currentTotal, previousTotal,
                RangeLabel(currentStart, currentEnd), RangeLabel(previousStart, previousEnd));

            return new ThroughputInfoDto(currentTotal, DailyAverage(currentTotal, periodDays), comparison);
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
            var comparison = CompareCounts(
                "Total Arrivals", currentTotal, previousTotal,
                RangeLabel(currentStart, currentEnd), RangeLabel(previousStart, previousEnd));

            return new ArrivalsInfoDto(currentTotal, DailyAverage(currentTotal, periodDays), comparison);
        }

        private static InfoWidgetComparisonDto CompareCounts(
            string metricLabel, int current, int previous, string currentLabel, string previousLabel)
            => new(
                DetermineIntCountDirection(current, previous), metricLabel, currentLabel, current.ToString(),
                previousLabel, previous.ToString(), ComputePercentageDelta(current, previous), null);

        private static string RangeLabel(DateTime start, DateTime end) => $"{start:yyyy-MM-dd} – {end:yyyy-MM-dd}";

        private static double DailyAverage(int total, int periodDays) => Math.Round((double)total / periodDays, 1);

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
            var comparison = CompareCounts(
                "WIP", currentCount, previousCount, $"{asOfDate:yyyy-MM-dd}", $"{previousDate:yyyy-MM-dd}");
            return new WipOverviewInfoDto(currentCount, comparison);
        }

        public static FeaturesWorkedOnInfoDto BuildFeaturesWorkedOnInfoDto(
            int currentCount, int previousCount, DateTime asOfDate, DateTime previousDate)
        {
            var comparison = CompareCounts(
                "Features Being Worked On", currentCount, previousCount, $"{asOfDate:yyyy-MM-dd}", $"{previousDate:yyyy-MM-dd}");
            return new FeaturesWorkedOnInfoDto(currentCount, comparison);
        }

        public static TotalWorkItemAgeInfoDto BuildTotalWorkItemAgeInfoDto(
            int currentAge, int previousAge, DateTime asOfDate, DateTime previousDate)
        {
            var comparison = CompareCounts(
                "Total Work Item Age", currentAge, previousAge, $"{asOfDate:yyyy-MM-dd}", $"{previousDate:yyyy-MM-dd}");
            return new TotalWorkItemAgeInfoDto(currentAge, comparison);
        }

        public static PredictabilityScoreInfoDto BuildPredictabilityScoreInfoDto(
            double currentScore, double previousScore,
            DateTime currentStart, DateTime currentEnd,
            DateTime previousStart, DateTime previousEnd)
            => BuildPredictabilityScoreInfoDto(
                new PeriodScore(currentScore, HasThroughput: true), new PeriodScore(previousScore, HasThroughput: true),
                currentStart, currentEnd, previousStart, previousEnd);

        public static PredictabilityScoreInfoDto BuildPredictabilityScoreInfoDto(
            PeriodScore current, PeriodScore previous,
            DateTime currentStart, DateTime currentEnd,
            DateTime previousStart, DateTime previousEnd)
        {
            const string metricLabel = "Predictability Score";

            // A period with nothing closed scores 0, which would pass for a fall or a rise.
            if (!current.HasThroughput)
            {
                return new PredictabilityScoreInfoDto(current.Score, NoComparison(metricLabel));
            }

            var currentPct = (int)Math.Round(current.Score * 100);
            var currentLabel = RangeLabel(currentStart, currentEnd);
            var previousLabel = RangeLabel(previousStart, previousEnd);

            if (!previous.HasThroughput)
            {
                return new PredictabilityScoreInfoDto(current.Score, new InfoWidgetComparisonDto(
                    "none", metricLabel, currentLabel, $"{currentPct}%", previousLabel, "–", null, null));
            }

            var previousPct = (int)Math.Round(previous.Score * 100);
            string direction;
            if (Math.Abs(currentPct - previousPct) <= 5) direction = "flat";
            else if (currentPct > previousPct) direction = "up";
            else direction = "down";

            var percentageDelta = $"{(currentPct - previousPct):+#;-#;0}pp";

            var comparison = new InfoWidgetComparisonDto(
                direction, metricLabel, currentLabel, $"{currentPct}%",
                previousLabel, $"{previousPct}%", percentageDelta, null);
            return new PredictabilityScoreInfoDto(current.Score, comparison);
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

        private static InfoWidgetComparisonDto NoComparison(string metricLabel)
            => new("none", metricLabel, null, null, null, null, null, null);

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
                return NoComparison(metricLabel);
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

            var currentLabel = RangeLabel(currentStart, currentEnd);
            var previousLabel = RangeLabel(previousStart, previousEnd);

            return new InfoWidgetComparisonDto(
                direction, metricLabel, currentLabel, null, previousLabel, null, null, detailRows);
        }
    }
}
