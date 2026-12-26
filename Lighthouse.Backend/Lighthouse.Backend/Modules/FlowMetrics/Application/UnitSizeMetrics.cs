using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The sizes of a unit's items. A leaf unit counts its own share of an item, an upper unit the whole item.
    /// </summary>
    public class UnitSizeMetrics(
        ILogger<UnitSizeMetrics> logger,
        UpperUnitItems upperUnitItems,
        ItemSizes itemSizes,
        IFeatureRepository featureRepository,
        UnitMetricsCaches caches,
        ILighthouseClock clock)
        : IUnitSizeMetrics
    {
        private readonly DailyCounts dailyCounts = new(clock);
        private readonly ProcessBehaviourCharts processBehaviourCharts = new(clock);

        public IEnumerable<Feature> ForSizeChart(Unit unit, DateTime startDate, DateTime endDate)
            => UnitItems.OnTheLevelOf(unit,
                leafUnit => ForSizeChartOfALeafUnit(leafUnit, startDate, endDate),
                upperUnit => ForSizeChartOfAnUpperUnit(upperUnit, startDate, endDate));

        public IEnumerable<PercentileValue> Percentiles(Unit unit, DateTime startDate, DateTime endDate)
            => UnitItems.OnTheLevelOf(unit,
                leafUnit => PercentilesOfALeafUnit(leafUnit, startDate, endDate),
                upperUnit => PercentilesOfAnUpperUnit(upperUnit, startDate, endDate));

        public FeatureSizePercentilesInfoDto PercentilesComparison(Unit unit, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Feature Size Percentiles Info for Unit {UnitName} from {StartDate} to {EndDate}", unit.Name, startDate.Date, endDate.Date);

            // Only an upper unit remembers its comparison: a leaf unit's sizes are read anew on every question.
            return UnitItems.OnTheLevelOf(unit,
                leafUnit => ComparisonWithThePeriodBefore(leafUnit, startDate, endDate),
                upperUnit => caches.Of(upperUnit).GetOrCalculate(upperUnit, $"FeatureSizePercentilesInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}",
                    () => ComparisonWithThePeriodBefore(upperUnit, startDate, endDate), logger));
        }

        public ProcessBehaviourChart ProcessBehaviour(Portfolio upperUnit, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
        {
            logger.LogDebug("Getting Feature Size Process Behaviour Chart for Unit {UnitName} between {StartDate} and {EndDate}", upperUnit.Name, startDate.Date, endDate.Date);

            return caches.Of(upperUnit).GetOrCalculate(upperUnit, $"FeatureSizeProcessBehaviourChart_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{MetricsCacheKey.AsOfSuffix(asOf ?? clock.Today)}", () =>
             {
                 var baseline = processBehaviourCharts.ResolveBaseline(upperUnit, startDate, endDate, asOf);
                 if (!baseline.Validation.IsValid)
                 {
                     return ProcessBehaviourCharts.InvalidBaselineChart(baseline, XAxisKind.DateTime);
                 }

                 var closedInTheBaseline = upperUnitItems.ClosedBetween(upperUnit, baseline.Start!.Value, baseline.End!.Value).ToList();
                 var closedInTheWindow = upperUnitItems.ClosedBetween(upperUnit, startDate, endDate).ToList();
                 var sizes = itemSizes.OfNow([.. closedInTheBaseline, .. closedInTheWindow]);

                 var baselineItems = ProcessBehaviourCharts.InClosingOrder(closedInTheBaseline.Where(f => sizes[f] > 0)).ToList();

                 var displayItems = ProcessBehaviourCharts.InClosingOrder(closedInTheWindow.Where(f => sizes[f] > 0)).ToList();

                 var baselineValues = baselineItems.Select(f => sizes[f]).ToArray();
                 var displayValues = displayItems.Select(f => sizes[f]).ToArray();

                 if (displayValues.Length == 0)
                 {
                     return new ProcessBehaviourChart
                     {
                         Status = BaselineStatus.InsufficientData,
                         StatusReason = "No closed features with a non-zero size were found in the selected date range.",
                         XAxisKind = XAxisKind.DateTime,
                         Average = 0,
                         UpperNaturalProcessLimit = 0,
                         LowerNaturalProcessLimit = 0,
                         BaselineConfigured = baseline.Configured,
                         DataPoints = [],
                     };
                 }

                 var xmrResult = XmRCalculator.Calculate(baselineValues, displayValues);

                 var dataPoints = new ProcessBehaviourChartDataPoint[displayItems.Count];
                 for (var i = 0; i < displayItems.Count; i++)
                 {
                     var feature = displayItems[i];
                     var xValue = feature.ClosedDate!.Value.ToString("yyyy-MM-ddTHH:mm:ssZ");
                     dataPoints[i] = new ProcessBehaviourChartDataPoint(xValue, sizes[feature], xmrResult.SpecialCauseClassifications[i], [feature.Id]);
                 }

                 return ProcessBehaviourCharts.ReadyChart(baseline, XAxisKind.DateTime, xmrResult, dataPoints);
             }, logger);
        }

        public FeatureSizeEstimationResponse AgainstEstimate(PortfolioOnItsConnection upperUnitOnItsConnection, DateTime startDate, DateTime endDate)
        {
            var upperUnit = upperUnitOnItsConnection.Portfolio;
            logger.LogDebug("Getting Feature Size Estimation Data for Unit {UnitName} between {StartDate} and {EndDate}", upperUnit.Name, startDate.Date, endDate.Date);

            var allFeatures = ForSizeChart(upperUnit, startDate, endDate);
            return EstimationCharts.BuildFeatureSizeEstimationResponse(upperUnitOnItsConnection, allFeatures);
        }

        private List<Feature> ForSizeChartOfALeafUnit(Team leafUnit, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting All Features For Size Chart for Unit {UnitName} between {StartDate} and {EndDate}", leafUnit.Name, startDate.Date, endDate.Date);

            var features = featureRepository.FeaturesWithRealWorkForTeam(leafUnit.Id, onlyIn: null)
                .Where(f =>
                    f.StateCategory == StateCategories.Done ||
                    f.StateCategory == StateCategories.ToDo ||
                    f.StateCategory == StateCategories.Doing)
                .ToList();

            return ItemSizes.InChartWindow(dailyCounts, features, startDate, endDate).ToList();
        }

        private List<Feature> ForSizeChartOfAnUpperUnit(Portfolio upperUnit, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting All Features For Size Chart for Unit {UnitName} between {StartDate} and {EndDate}", upperUnit.Name, startDate.Date, endDate.Date);

            var allFeatures = upperUnitItems.ToDoInProgressOrDone(upperUnit);

            return ItemSizes.InChartWindow(dailyCounts, allFeatures, startDate, endDate).ToList();
        }

        private IEnumerable<PercentileValue> PercentilesOfALeafUnit(Team leafUnit, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Size Percentiles for Unit {UnitName} between {StartDate} and {EndDate}", leafUnit.Name, startDate.Date, endDate.Date);

            var doneFeatures = featureRepository.FeaturesWithRealWorkForTeam(leafUnit.Id, onlyIn: StateCategories.Done);

            var sizes = dailyCounts.ClosedInDateRange(doneFeatures, startDate, endDate)
                .Select(f => f.SizeFor(leafUnit.Id))
                .ToList();

            return PercentilesOf(sizes);
        }

        private IEnumerable<PercentileValue> PercentilesOfAnUpperUnit(Portfolio upperUnit, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Size Percentiles for Unit {UnitName} between {StartDate} and {EndDate}", upperUnit.Name, startDate.Date, endDate.Date);

            return caches.Of(upperUnit).GetOrCalculate(upperUnit, $"SizePercentiles_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var closedFeaturesInDateRange = upperUnitItems.ClosedBetween(upperUnit, startDate, endDate).ToList();
                var sizeOfEach = itemSizes.OfNow(closedFeaturesInDateRange);
                var sizes = closedFeaturesInDateRange.Select(f => sizeOfEach[f]).Where(s => s > 0).ToList();

                return PercentilesOf(sizes);
            }, logger);
        }

        private static IEnumerable<PercentileValue> PercentilesOf(List<int> sizes)
            => sizes.Count == 0 ? [] : StandardPercentiles.BuildPercentiles(sizes);

        private FeatureSizePercentilesInfoDto ComparisonWithThePeriodBefore(Unit unit, DateTime startDate, DateTime endDate)
        {
            var currentPercentiles = Percentiles(unit, startDate, endDate).ToList();
            var periodDays = (endDate.Date - startDate.Date).Days + 1;
            var previousEnd = startDate.AddDays(-1);
            var previousStart = startDate.AddDays(-periodDays);
            var previousPercentiles = Percentiles(unit, previousStart, previousEnd).ToList();

            return PeriodComparison.BuildFeatureSizePercentilesInfoDto(currentPercentiles, previousPercentiles, currentStart: startDate, currentEnd: endDate, previousStart: previousStart, previousEnd: previousEnd);
        }
    }
}
