using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Judges the values of the shown days or items against the limits of a baseline.
    /// </summary>
    public class ProcessBehaviourCharts(ILighthouseClock clock)
    {
        public ProcessBehaviourChart BuildThroughputProcessBehaviourChart(
            Unit owner,
            DateTime displayStart,
            DateTime displayEnd,
            Func<DateTime, DateTime, Throughput> getThroughput,
            DateOnly? asOf = null)
        {
            return BuildDailyProcessBehaviourChart(owner, displayStart, displayEnd, (start, end) => getThroughput(start, end).ItemsPerDay, asOf);
        }

        public ProcessBehaviourChart BuildDailyRunChartProcessBehaviourChart(
            Unit owner,
            DateTime displayStart,
            DateTime displayEnd,
            Func<DateTime, DateTime, RunChartData> getRunChartData,
            DateOnly? asOf = null)
        {
            return BuildDailyProcessBehaviourChart(owner, displayStart, displayEnd, (start, end) => ItemsPerDayOf(getRunChartData(start, end)), asOf);
        }

        public ResolvedBaseline ResolveBaseline(Unit owner, DateTime displayStart, DateTime displayEnd, DateOnly? asOf)
        {
            var today = asOf ?? clock.Today;
            var configuredStart = owner.ProcessBehaviourChartBaselineStartDate;
            var configuredEnd = owner.ProcessBehaviourChartBaselineEndDate;

            if (configuredStart != null || configuredEnd != null)
            {
                var validation = BaselineValidationService.Validate(configuredStart, configuredEnd, owner.DoneItemsCutoffDays, today);
                return new ResolvedBaseline(configuredStart, configuredEnd, true, validation);
            }

            var displayWindowValidation = BaselineValidationService.ValidateDisplayWindowAsBaseline(displayStart, displayEnd, owner.DoneItemsCutoffDays, today);
            return new ResolvedBaseline(displayStart, displayEnd, false, displayWindowValidation);
        }

        public static ProcessBehaviourChart InvalidBaselineChart(ResolvedBaseline baseline, XAxisKind xAxisKind)
        {
            return new ProcessBehaviourChart
            {
                Status = BaselineStatus.BaselineInvalid,
                StatusReason = baseline.Validation.ErrorMessage,
                XAxisKind = xAxisKind,
                Average = 0,
                UpperNaturalProcessLimit = 0,
                LowerNaturalProcessLimit = 0,
                BaselineConfigured = baseline.Configured,
                DataPoints = [],
            };
        }

        private ProcessBehaviourChart BuildDailyProcessBehaviourChart(
            Unit owner,
            DateTime displayStart,
            DateTime displayEnd,
            Func<DateTime, DateTime, IReadOnlyList<IReadOnlyList<WorkItemBase>>> getItemsPerDay,
            DateOnly? asOf)
        {
            var baseline = ResolveBaseline(owner, displayStart, displayEnd, asOf);
            if (!baseline.Validation.IsValid)
            {
                return InvalidBaselineChart(baseline, XAxisKind.Date);
            }

            var baselineDays = getItemsPerDay(baseline.Start!.Value, baseline.End!.Value);
            var displayDays = getItemsPerDay(displayStart, displayEnd);

            var baselineValues = ExtractDailyCounts(baselineDays);
            var displayValues = ExtractDailyCounts(displayDays);

            var xmrResult = XmRCalculator.Calculate(baselineValues, displayValues);

            var dataPoints = BuildDataPoints(displayDays, displayStart, xmrResult);

            return new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.Date,
                Average = xmrResult.Average,
                UpperNaturalProcessLimit = xmrResult.UpperNaturalProcessLimit,
                LowerNaturalProcessLimit = xmrResult.LowerNaturalProcessLimit,
                BaselineConfigured = baseline.Configured,
                DataPoints = dataPoints,
            };
        }

        public ProcessBehaviourChart BuildTotalWorkItemAgeProcessBehaviourChart(
            Unit owner,
            DateTime displayStart,
            DateTime displayEnd,
            Func<DateTime, DateTime, (int[] Values, int[][] WorkItemIdsPerDay)> getDailyValues,
            DateOnly? asOf = null)
        {
            var baseline = ResolveBaseline(owner, displayStart, displayEnd, asOf);
            if (!baseline.Validation.IsValid)
            {
                return InvalidBaselineChart(baseline, XAxisKind.Date);
            }

            var baselineResult = getDailyValues(baseline.Start!.Value, baseline.End!.Value);
            var displayResult = getDailyValues(displayStart, displayEnd);

            var xmrResult = XmRCalculator.Calculate(baselineResult.Values, displayResult.Values);

            var totalDays = displayResult.Values.Length;
            var dataPoints = new ProcessBehaviourChartDataPoint[totalDays];

            for (var i = 0; i < totalDays; i++)
            {
                var date = displayStart.AddDays(i).ToString("yyyy-MM-dd");
                dataPoints[i] = new ProcessBehaviourChartDataPoint(
                    date,
                    displayResult.Values[i],
                    xmrResult.SpecialCauseClassifications[i],
                    displayResult.WorkItemIdsPerDay[i]);
            }

            return new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.Date,
                Average = xmrResult.Average,
                UpperNaturalProcessLimit = xmrResult.UpperNaturalProcessLimit,
                LowerNaturalProcessLimit = xmrResult.LowerNaturalProcessLimit,
                BaselineConfigured = baseline.Configured,
                DataPoints = dataPoints,
            };
        }

        public ProcessBehaviourChart BuildCycleTimeProcessBehaviourChart(
            Unit owner,
            DateTime displayStart,
            DateTime displayEnd,
            Func<DateTime, DateTime, IEnumerable<WorkItemBase>> getClosedItems,
            DateOnly? asOf = null)
        {
            var baseline = ResolveBaseline(owner, displayStart, displayEnd, asOf);
            if (!baseline.Validation.IsValid)
            {
                return InvalidBaselineChart(baseline, XAxisKind.DateTime);
            }

            var baselineItems = InClosingOrder(getClosedItems(baseline.Start!.Value, baseline.End!.Value)
                .Where(i => i.CycleTime(clock.Zone) > 0))
                .ToList();

            var displayItems = InClosingOrder(getClosedItems(displayStart, displayEnd)
                .Where(i => i.CycleTime(clock.Zone) > 0))
                .ToList();

            var baselineValues = baselineItems.Select(i => i.CycleTime(clock.Zone)).ToArray();
            var displayValues = displayItems.Select(i => i.CycleTime(clock.Zone)).ToArray();

            var xmrResult = XmRCalculator.Calculate(baselineValues, displayValues);

            var dataPoints = new ProcessBehaviourChartDataPoint[displayItems.Count];

            for (var i = 0; i < displayItems.Count; i++)
            {
                var item = displayItems[i];
                var xValue = item.ClosedDate!.Value.ToString("yyyy-MM-ddTHH:mm:ssZ");
                dataPoints[i] = new ProcessBehaviourChartDataPoint(
                    xValue,
                    item.CycleTime(clock.Zone),
                    xmrResult.SpecialCauseClassifications[i],
                    [item.Id]);
            }

            return new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.DateTime,
                Average = xmrResult.Average,
                UpperNaturalProcessLimit = xmrResult.UpperNaturalProcessLimit,
                LowerNaturalProcessLimit = xmrResult.LowerNaturalProcessLimit,
                BaselineConfigured = baseline.Configured,
                DataPoints = dataPoints,
            };
        }

        internal static IOrderedEnumerable<TItem> InClosingOrder<TItem>(IEnumerable<TItem> items) where TItem : WorkItemBase
            => items.OrderBy(item => item.ClosedDate).ThenBy(item => item.Id);

        private static IReadOnlyList<IReadOnlyList<WorkItemBase>> ItemsPerDayOf(RunChartData runChart)
            => [.. Enumerable.Range(0, runChart.History).Select(day => runChart.WorkItemsPerUnitOfTime[day])];

        private static int[] ExtractDailyCounts(IReadOnlyList<IReadOnlyList<WorkItemBase>> itemsPerDay)
            => [.. itemsPerDay.Select(items => items.Count)];

        private static ProcessBehaviourChartDataPoint[] BuildDataPoints(
            IReadOnlyList<IReadOnlyList<WorkItemBase>> displayDays,
            DateTime displayStart,
            XmRResult xmrResult)
        {
            var totalDays = displayDays.Count;
            var dataPoints = new ProcessBehaviourChartDataPoint[totalDays];

            for (var i = 0; i < totalDays; i++)
            {
                var date = displayStart.AddDays(i).ToString("yyyy-MM-dd");
                var workItems = displayDays[i];
                var workItemIds = workItems.Select(w => w.Id).ToArray();

                dataPoints[i] = new ProcessBehaviourChartDataPoint(
                    date,
                    workItems.Count,
                    xmrResult.SpecialCauseClassifications[i],
                    workItemIds);
            }

            return dataPoints;
        }
    }
}
