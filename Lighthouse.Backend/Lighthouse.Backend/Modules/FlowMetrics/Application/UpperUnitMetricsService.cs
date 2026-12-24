using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class UpperUnitMetricsService(
        ILogger<UpperUnitMetricsService> logger,
        IFeatureRepository featureRepository,
        UnitMetricsCaches caches,
        IHowManyForecaster forecaster,
        IBlackoutPeriodService blackoutPeriodService,
        IFeatureStateTransitionRepository featureStateTransitionRepository,
        ILighthouseClock clock,
        ItemSizes itemSizes,
        ICycleTimeOutlierDefinition? outlierDefinition = null)
        : BaseMetricsService(caches, forecaster, clock),
            IUpperUnitMetricsService
    {
        private static readonly IReadOnlyList<int> DefaultPacePercentiles = [50, 70, 85, 95];
        private readonly ICycleTimeOutlierDefinition cycleTimeOutlierDefinition = outlierDefinition ?? ICycleTimeOutlierDefinition.Default;

        public Throughput GetThroughputForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Throughput for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"Throughput_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var portfolioFeatures = featureRepository.DoneFeaturesOfPortfolio(portfolio.Id);

                return GenerateThroughput(startDate, endDate, portfolioFeatures);
            }, logger);
        }

        public ProcessBehaviourChart GetThroughputProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
        {
            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"ThroughputProcessBehaviourChart_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{AsOfCacheKeyPart(asOf)}", () =>
            {
                return BuildThroughputProcessBehaviourChart(portfolio, startDate, endDate,
                    (s, e) => GetThroughputForPortfolio(portfolio, s, e), asOf);
            }, logger);
        }

        public ProcessBehaviourChart GetWipProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
        {
            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"WipProcessBehaviourChart_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{AsOfCacheKeyPart(asOf)}", () =>
            {
                return BuildDailyRunChartProcessBehaviourChart(portfolio, startDate, endDate,
                    (s, e) => GetFeaturesInProgressOverTimeForPortfolio(portfolio, s, e), asOf);
            }, logger);
        }

        public ProcessBehaviourChart GetTotalWorkItemAgeProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
        {
            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"TotalWorkItemAgeProcessBehaviourChart_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{AsOfCacheKeyPart(asOf)}", () =>
             {
                 return BuildTotalWorkItemAgeProcessBehaviourChart(portfolio, startDate, endDate,
                     (s, e) => GetTotalWorkItemAgeOverTime(portfolio, s, e), asOf);
             }, logger);
        }

        public ProcessBehaviourChart GetCycleTimeProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
        {
            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"CycleTimeProcessBehaviourChart_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{AsOfCacheKeyPart(asOf)}", () =>
             {
                 return BuildCycleTimeProcessBehaviourChart(portfolio, startDate, endDate,
                     (s, e) => GetFeaturesClosedInDateRange(portfolio, s, e), asOf);
             }, logger);
        }

        public OutlierVerdict GetCycleTimeOutliers(Portfolio portfolio, DateTime startDate, DateTime endDate, int? definitionId)
        {
            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"CycleTimeOutliers_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{CycleTimeMeasureCacheKeyPart(definitionId)}{AsOfCacheKeyPart(null)}", () =>
                BuildCycleTimeOutliers(portfolio, startDate, endDate, definitionId, cycleTimeOutlierDefinition, CycleTimeItemsOf(portfolio)), logger);
        }

        private CycleTimeItemSource<Feature> CycleTimeItemsOf(Portfolio portfolio) => new(
            (startDate, endDate) => GetFeaturesClosedInDateRange(portfolio, startDate, endDate).ToList(),
            () => featureRepository.DoingOrDoneFeaturesOfPortfolio(portfolio.Id),
            AssociateSyncedTransitions);

        public ProcessBehaviourChart GetFeatureSizeProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
        {
            logger.LogDebug("Getting Feature Size Process Behaviour Chart for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"FeatureSizeProcessBehaviourChart_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{AsOfCacheKeyPart(asOf)}", () =>
             {
                 var baseline = ResolveBaseline(portfolio, startDate, endDate, asOf);
                 if (!baseline.Validation.IsValid)
                 {
                     return InvalidBaselineChart(baseline, XAxisKind.DateTime);
                 }

                 var closedInTheBaseline = GetFeaturesClosedInDateRange(portfolio, baseline.Start!.Value, baseline.End!.Value).ToList();
                 var closedInTheWindow = GetFeaturesClosedInDateRange(portfolio, startDate, endDate).ToList();
                 var sizes = SizesOf([.. closedInTheBaseline, .. closedInTheWindow]);

                 var baselineItems = closedInTheBaseline
                     .Where(f => sizes[f] > 0)
                     .OrderBy(f => f.ClosedDate)
                     .ThenBy(f => f.Id)
                     .ToList();

                 var displayItems = closedInTheWindow
                     .Where(f => sizes[f] > 0)
                     .OrderBy(f => f.ClosedDate)
                     .ThenBy(f => f.Id)
                     .ToList();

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
             }, logger);
        }

        public RunChartData GetFeaturesInProgressOverTimeForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Features In Progress Over Time for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"FeaturesInProgressOverTime_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var features = featureRepository.DoingOrDoneFeaturesOfPortfolio(portfolio.Id);

                return new RunChartData(GenerateWorkInProgressByDay(startDate, endDate, features));
            }, logger);
        }

        public IReadOnlyList<int> GetDailyTotalWorkItemAgeForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => Caches.Of(portfolio).GetOrCalculate(portfolio, $"TotalWorkItemAgeOverTime_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}",
                () => Array.AsReadOnly(GetTotalWorkItemAgeOverTime(portfolio, startDate, endDate).Values), logger);

        private (int[] Values, int[][] WorkItemIdsPerDay) GetTotalWorkItemAgeOverTime(Portfolio portfolio, DateTime startDate,
            DateTime endDate)
        {
            logger.LogDebug("Getting Total Work Item Age Over Time for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            var features = featureRepository.DoingOrDoneFeaturesOfPortfolio(portfolio.Id);

            var wiaOverTime = GenerateTotalWorkItemAgeByDay(
                startDate,
                endDate,
                features);

            logger.LogDebug("Finished calculating Total Work Item Age Over Time for Portfolio {PortfolioName}", portfolio.Name);

            return wiaOverTime;
        }

        public RunChartData GetStartedItemsForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Started Items for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"StartedItems_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var startedItems = featureRepository.DoingOrDoneFeaturesOfPortfolio(portfolio.Id);

                return new RunChartData(GenerateStartedRunChart(startDate, endDate, startedItems));
            }, logger);
        }

        public RunChartData GetArrivalsForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            return GetStartedItemsForPortfolio(portfolio, startDate, endDate);
        }

        public ProcessBehaviourChart GetArrivalsProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
        {
            return BuildDailyRunChartProcessBehaviourChart(portfolio, startDate, endDate,
                (s, e) => GetArrivalsForPortfolio(portfolio, s, e), asOf);
        }

        public ForecastPredictabilityScore GetMultiItemForecastPredictabilityScoreForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"ForecastPredictabilityScore_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var blackoutDays = blackoutPeriodService.GetEffectiveBlackoutDays(startDate, endDate).GetBlackoutDayIndices(startDate, endDate);
                var throughput = GetThroughputForPortfolio(portfolio, startDate, endDate).WithoutDays(blackoutDays);
                return GetMultiItemForecastPredictabilityScore(throughput);
            }, logger);
        }

        public IEnumerable<Feature> GetInProgressFeaturesForPortfolio(Portfolio portfolio, DateTime asOfDate)
        {
            logger.LogDebug("Getting WIP snapshot for Portfolio {PortfolioName} at {EndDate}", portfolio.Name, asOfDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"WipSnapshot_{asOfDate:yyyy-MM-dd}", () =>
            {
                var features = featureRepository.DoingOrDoneFeaturesOfPortfolio(portfolio.Id);

                return GenerateWorkInProgressByDay(asOfDate, asOfDate, features)[0].OfType<Feature>();
            }
            , logger);
        }

        /// <summary>
        /// The state each of <paramref name="features"/> held on <paramref name="asOfDate"/>, keyed by
        /// feature id. Features absent from the result have no history covering that day and keep
        /// their current state.
        /// </summary>
        /// <remarks>
        /// The team side applies the same rule by projecting onto WorkItem copies; a Feature cannot be
        /// copied without dropping the forecast/work/portfolio data FeatureDto reads, and these
        /// entities are EF-tracked, so the projection is handed to the DTO instead of written onto
        /// the entity. See StateHistory.ResolveStateAsOf.
        /// </remarks>
        public IReadOnlyDictionary<int, StateAsOf> GetFeatureStatesAsOf(Portfolio portfolio, IReadOnlyCollection<Feature> features, DateTime asOfDate)
        {
            var featureIds = features.Select(feature => feature.Id).ToHashSet();
            var transitionsByFeature = StateHistory.GroupTransitionsByItem(featureStateTransitionRepository
                .TransitionsOfFeatures(featureIds)
                .Select(transition => (transition.FeatureId, ToWorkItemStateTransition(transition))));

            return transitionsByFeature
                .Select(entry => (FeatureId: entry.Key, StateOnDay: StateHistory.ResolveStateAsOf(entry.Value, asOfDate)))
                .Where(entry => entry.StateOnDay != null)
                .ToDictionary(
                    entry => entry.FeatureId,
                    entry => new StateAsOf(
                        entry.StateOnDay!.ToState,
                        portfolio.CategoryOfDisplayName(entry.StateOnDay.ToState),
                        entry.StateOnDay.TransitionedAt));
        }

        public IEnumerable<Feature> GetBlockedEligibleFeaturesForPortfolio(Portfolio portfolio)
        {
            // Stryker disable once all: diagnostic log text is not behaviour
            logger.LogDebug("Getting blocked-eligible (To Do + In Progress) features for Portfolio {PortfolioName}", portfolio.Name);

            // Features in an open state category (To Do OR Doing) are eligible to read as blocked — a
            // feature can sit in To Do because it is blocked. Done/Unknown are excluded. The blocked-rule
            // match is applied by the caller via IBlockedItemService.
            return featureRepository.ToDoOrDoingFeaturesOfPortfolio(portfolio.Id);
        }

        public IEnumerable<PercentileValue> GetCycleTimePercentilesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Cycle Time Percentiles for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"CycleTimePercentiles_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var closedFeaturesInDateRange = GetFeaturesClosedInDateRange(portfolio, startDate, endDate);
                var cycleTimes = closedFeaturesInDateRange.Select(f => f.CycleTime(Clock.Zone)).Where(ct => ct > 0).ToList();

                if (cycleTimes.Count == 0)
                {
                    return Enumerable.Empty<PercentileValue>();
                }

                return
                [
                    new PercentileValue(50, PercentileCalculator.CalculatePercentile(cycleTimes, 50)),
                    new PercentileValue(70, PercentileCalculator.CalculatePercentile(cycleTimes, 70)),
                    new PercentileValue(85, PercentileCalculator.CalculatePercentile(cycleTimes, 85)),
                    new PercentileValue(95, PercentileCalculator.CalculatePercentile(cycleTimes, 95))
                ];
            }, logger);
        }

        public IEnumerable<PercentileValue> GetWorkItemAgePercentilesForPortfolio(Portfolio portfolio, DateTime endDate)
        {
            logger.LogDebug("Getting Work Item Age Percentiles for Portfolio {PortfolioName} at {EndDate}", portfolio.Name, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"WorkItemAgePercentiles_{endDate:yyyy-MM-dd}", () =>
            {
                // Age is measured on the last day of the selected range, not today: the Features are
                // already the ones in progress on that day, and measuring them against today would
                // zero every Feature that has closed since. An age of zero means the Feature had not
                // started on that day, so it is left out.
                var ages = GetInProgressFeaturesForPortfolio(portfolio, endDate).Select(f => f.AgeOnDay(Clock.Zone, DateOnly.FromDateTime(endDate))).Where(age => age > 0).ToList();

                return BuildPercentiles(ages);
            }, logger);
        }

        public IEnumerable<AgeInStatePercentilesDto> GetAgeInStatePercentilesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Age In State Percentiles for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"AgeInStatePercentiles_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var completedFeatures = GetFeaturesClosedInDateRange(portfolio, startDate, endDate).ToList();
                var completedItemsWithTransitions = AssociateSyncedTransitions(completedFeatures);
                var cycleTimePercentiles = GetCycleTimePercentilesForPortfolio(portfolio, startDate, endDate).ToList();

                return AgeInStateCalculator.ComputeAgeInStatePercentiles(completedItemsWithTransitions, portfolio.DisplayStatesFor(StateCategories.Doing), DefaultPacePercentiles, cycleTimePercentiles).ToList();
            }, logger);
        }

        public CumulativeStateTimeDto GetCumulativeStateTimeForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null, int? definitionId = null)
        {
            logger.LogDebug("Getting Cumulative State Time for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            var scopedDefinition = definitionId is > 0
                ? portfolio.CycleTimeDefinitions.FirstOrDefault(candidate => candidate.Id == definitionId && portfolio.IsCycleTimeDefinitionValid(candidate))
                : null;
            var scopeSuffix = scopedDefinition != null ? $"_Def_{definitionId}" : string.Empty;

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"CumulativeStateTime_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{MetricsCacheKey.SelectionCacheSuffix(itemIds)}{scopeSuffix}", () =>
            {
                var candidateItems = CumulativeStateTimeCalculator.NarrowToSelectedItems(ResolveCumulativeStateTimeCandidates(portfolio, startDate, endDate), itemIds);
                var stateOrder = ResolveCumulativeStateOrder(portfolio, scopedDefinition);

                var states = CumulativeStateTimeCalculator.ComputeCumulativeStateTime(candidateItems, stateOrder, endDate);
                return new CumulativeStateTimeDto(states);
            }, logger);
        }

        private static IReadOnlyList<string> ResolveCumulativeStateOrder(Portfolio portfolio, CycleTimeDefinition? scopedDefinition)
        {
            if (scopedDefinition == null)
            {
                return BuildCumulativeWorkflowStateOrder(portfolio);
            }

            var displayStatesInOrder = NamedCycleTimeCalculator.DisplayStatesInOrder(portfolio);
            var startState = NamedCycleTimeCalculator.ResolveBoundaryState(portfolio, displayStatesInOrder, scopedDefinition.StartState);
            var endState = NamedCycleTimeCalculator.ResolveBoundaryState(portfolio, displayStatesInOrder, scopedDefinition.EndState);
            return NamedCycleTimeCalculator.ScopedCumulativeStateOrder(displayStatesInOrder, startState, endState);
        }

        public IReadOnlyList<CycleTimeFeature> GetNamedCycleTimeDataForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate, int? definitionId = null)
        {
            logger.LogDebug("Getting Named Cycle Time Data for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            if (definitionId.HasValue)
            {
                return NamedCycleTimePopulation(portfolio, definitionId.Value, startDate, endDate, CycleTimeItemsOf(portfolio))
                    .Select(entry => new CycleTimeFeature(entry.Item, [entry.Value]))
                    .ToList();
            }

            var displayStatesInOrder = NamedCycleTimeCalculator.DisplayStatesInOrder(portfolio);
            var resolvedDefinitions = NamedCycleTimeCalculator.ResolveValidNamedDefinitions(portfolio, displayStatesInOrder);

            var closedFeatures = GetFeaturesClosedInDateRange(portfolio, startDate, endDate).ToList();
            var itemsWithTransitions = AssociateSyncedTransitions(closedFeatures);
            var namedByItemId = itemsWithTransitions.ToDictionary(
                item => item.Id,
                item => (IReadOnlyList<NamedCycleTimeValue>)NamedCycleTimeCalculator.NamedValuesForItem(item, displayStatesInOrder, resolvedDefinitions));

            return closedFeatures
                .Select(feature => new CycleTimeFeature(
                    feature,
                    namedByItemId.TryGetValue(feature.Id, out var named) ? named : []))
                .ToList();
        }

        public IEnumerable<PercentileValue> GetNamedCycleTimePercentilesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate, int definitionId)
        {
            logger.LogDebug("Getting Named Cycle Time Percentiles for Portfolio {PortfolioName} definition {DefinitionId} between {StartDate} and {EndDate}", portfolio.Name, definitionId, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"NamedCycleTimePercentiles_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}_Def_{definitionId}", () =>
                BuildPercentiles(NamedCycleTimesBetween(portfolio, definitionId, CycleTimeItemsOf(portfolio))(startDate, endDate)), logger);
        }

        public CumulativeStateTimeItemsDto GetCumulativeStateTimeItemsForPortfolio(Portfolio portfolio, string state, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null)
        {
            logger.LogDebug("Getting Cumulative State Time Items for Portfolio {PortfolioName} in state {State} between {StartDate} and {EndDate}", portfolio.Name, state, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"CumulativeStateTime_Items_{state}_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{MetricsCacheKey.SelectionCacheSuffix(itemIds)}", () =>
            {
                var candidateItems = CumulativeStateTimeCalculator.NarrowToSelectedItems(ResolveCumulativeStateTimeCandidates(portfolio, startDate, endDate), itemIds);
                var items = CumulativeStateTimeCalculator.ComputeCumulativeStateTimeItems(candidateItems, state, endDate)
                    .OrderByDescending(item => item.DaysContributed)
                    .ToList();

                return new CumulativeStateTimeItemsDto(state, items);
            }, logger);
        }

        public CumulativeStateTimeCandidatesDto GetCumulativeStateTimeCandidatesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Cumulative State Time Candidates for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"CumulativeStateTime_Candidates_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var candidateItems = ResolveCumulativeStateTimeCandidates(portfolio, startDate, endDate);
                return new CumulativeStateTimeCandidatesDto(CumulativeStateTimeCalculator.ProjectCumulativeStateTimeCandidates(candidateItems));
            }, logger);
        }

        private List<WorkItem> ResolveCumulativeStateTimeCandidates(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            var portfolioFeatures = featureRepository.EveryFeatureOfPortfolio(portfolio.Id);
            var itemsWithTransitions = AssociateSyncedTransitions(portfolioFeatures);

            return itemsWithTransitions
                .Where(item => item.StateCategory != StateCategories.ToDo)
                .Where(item => IntersectsWindow(item, startDate, endDate) || IsInFlightAtWindowEnd(item, endDate))
                .ToList();
        }

        private List<WorkItem> AssociateSyncedTransitions(IReadOnlyCollection<Feature> features)
        {
            var featureIds = features.Select(feature => feature.Id).ToHashSet();
            var transitionsByFeature = StateHistory.GroupTransitionsByItem(featureStateTransitionRepository
                .TransitionsOfFeatures(featureIds)
                .Select(transition => (transition.FeatureId, ToWorkItemStateTransition(transition))));

            return features
                .Select(feature => new WorkItem
                {
                    Id = feature.Id,
                    ReferenceId = feature.ReferenceId,
                    ParentReferenceId = feature.ParentReferenceId,
                    Name = feature.Name,
                    Type = feature.Type,
                    State = feature.State,
                    StateCategory = feature.StateCategory,
                    Url = feature.Url,
                    CreatedDate = feature.CreatedDate,
                    StartedDate = feature.StartedDate,
                    ClosedDate = feature.ClosedDate,
                    CurrentStateEnteredAt = feature.CurrentStateEnteredAt,
                    SyncedTransitions = transitionsByFeature.TryGetValue(feature.Id, out var transitions) ? transitions : [],
                })
                .ToList();
        }

        private static bool IntersectsWindow(WorkItem item, DateTime startDate, DateTime endDate)
        {
            if (!item.StartedDate.HasValue || item.SyncedTransitions.Count == 0)
            {
                return false;
            }

            var exits = item.SyncedTransitions
                .OrderBy(transition => transition.TransitionedAt)
                .Select(transition => transition.TransitionedAt)
                .ToList();

            return exits
                .Prepend(item.StartedDate.Value)
                .Zip(exits, (entry, exit) => entry <= endDate && exit >= startDate)
                .Any(intersects => intersects);
        }

        private static bool IsInFlightAtWindowEnd(WorkItem item, DateTime endDate)
        {
            return item.StateCategory != StateCategories.Done
                && item.CurrentStateEnteredAt.HasValue
                && item.CurrentStateEnteredAt.Value <= endDate;
        }

        private static List<string> BuildCumulativeWorkflowStateOrder(Portfolio portfolio)
        {
            return portfolio.DisplayStatesFor(StateCategories.Doing);
        }

        private static WorkItemStateTransition ToWorkItemStateTransition(FeatureStateTransition transition)
        {
            return new WorkItemStateTransition
            {
                WorkItemId = transition.FeatureId,
                FromState = transition.FromState,
                ToState = transition.ToState,
                TransitionedAt = transition.TransitionedAt,
            };
        }

        public IEnumerable<Feature> GetCycleTimeDataForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Cycle Time Data for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return GetFeaturesClosedInDateRange(portfolio, startDate, endDate).ToList();
        }

        public IEnumerable<PercentileValue> GetSizePercentilesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Size Percentiles for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"SizePercentiles_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var closedFeaturesInDateRange = GetFeaturesClosedInDateRange(portfolio, startDate, endDate).ToList();
                var sizeOfEach = SizesOf(closedFeaturesInDateRange);
                var sizes = closedFeaturesInDateRange.Select(f => sizeOfEach[f]).Where(s => s > 0).ToList();

                if (sizes.Count == 0)
                {
                    return Enumerable.Empty<PercentileValue>();
                }

                return
                [
                    new PercentileValue(50, PercentileCalculator.CalculatePercentile(sizes, 50)),
                    new PercentileValue(70, PercentileCalculator.CalculatePercentile(sizes, 70)),
                    new PercentileValue(85, PercentileCalculator.CalculatePercentile(sizes, 85)),
                    new PercentileValue(95, PercentileCalculator.CalculatePercentile(sizes, 95))
                ];
            }, logger);
        }

        private IReadOnlyDictionary<Feature, int> SizesOf(IReadOnlyCollection<Feature> items)
            => itemSizes.OfNow(items);

        public IEnumerable<Feature> GetAllFeaturesForSizeChart(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting All Features For Size Chart for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            var allFeatures = featureRepository.ToDoDoingOrDoneFeaturesOfPortfolio(portfolio.Id);

            return InSizeChartWindow(allFeatures, startDate, endDate).ToList();
        }

        public EstimationVsCycleTimeResponse GetEstimationVsCycleTimeData(PortfolioOnItsConnection portfolioOnItsConnection, DateTime startDate, DateTime endDate)
        {
            var portfolio = portfolioOnItsConnection.Portfolio;
            logger.LogDebug("Getting Estimation vs Cycle Time Data for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"EstimationVsCycleTime_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var closedFeatures = GetFeaturesClosedInDateRange(portfolio, startDate, endDate);
                return BuildEstimationVsCycleTimeResponse(portfolioOnItsConnection, closedFeatures);
            }, logger);
        }

        public FeatureSizeEstimationResponse GetFeatureSizeEstimationData(PortfolioOnItsConnection portfolioOnItsConnection, DateTime startDate, DateTime endDate)
        {
            var portfolio = portfolioOnItsConnection.Portfolio;
            logger.LogDebug("Getting Feature Size Estimation Data for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            var allFeatures = GetAllFeaturesForSizeChart(portfolio, startDate, endDate);
            return BuildFeatureSizeEstimationResponse(portfolioOnItsConnection, allFeatures);
        }

        public int GetTotalWorkItemAge(Portfolio portfolio, DateTime endDate)
        {
            logger.LogDebug("Getting Total Work Item Age snapshot for Portfolio {PortfolioName} at {EndDate}", portfolio.Name, endDate.Date);

            var totalWorkItemAge = Caches.Of(portfolio).GetOrCalculate(portfolio, $"TotalWorkItemAge_{endDate:yyyy-MM-dd}", () =>
             {
                 var features = featureRepository.DoingOrDoneFeaturesOfPortfolio(portfolio.Id);

                 var (values, _) = GenerateTotalWorkItemAgeByDay(endDate, endDate, features);
                 return new InfoMetric(values[0]);
             }, logger);

            return totalWorkItemAge.Value;
        }

        public ThroughputInfoDto GetThroughputInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Throughput Info for Portfolio {PortfolioName} from {StartDate} to {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"ThroughputInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
             {
                 var currentThroughput = GetThroughputForPortfolio(portfolio, startDate, endDate);
                 var periodDays = (endDate.Date - startDate.Date).Days + 1;
                 var previousEnd = startDate.AddDays(-1);
                 var previousStart = startDate.AddDays(-periodDays);
                 var previousThroughput = GetThroughputForPortfolio(portfolio, previousStart, previousEnd);

                 return BuildThroughputInfoDto(currentThroughput.Total, previousThroughput.Total, periodDays, startDate, endDate, previousStart, previousEnd);
             }, logger);
        }

        public ArrivalsInfoDto GetArrivalsInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Arrivals Info for Portfolio {PortfolioName} from {StartDate} to {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"ArrivalsInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
             {
                 var currentArrivals = GetArrivalsForPortfolio(portfolio, startDate, endDate);
                 var periodDays = (endDate.Date - startDate.Date).Days + 1;
                 var previousEnd = startDate.AddDays(-1);
                 var previousStart = startDate.AddDays(-periodDays);
                 var previousArrivals = GetArrivalsForPortfolio(portfolio, previousStart, previousEnd);

                 return BuildArrivalsInfoDto(currentArrivals.Total, previousArrivals.Total, periodDays, startDate, endDate, previousStart, previousEnd);
             }, logger);
        }

        public FeatureSizePercentilesInfoDto GetFeatureSizePercentilesInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Feature Size Percentiles Info for Portfolio {PortfolioName} from {StartDate} to {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"FeatureSizePercentilesInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var currentPercentiles = GetSizePercentilesForPortfolio(portfolio, startDate, endDate).ToList();
                var periodDays = (endDate.Date - startDate.Date).Days + 1;
                var previousEnd = startDate.AddDays(-1);
                var previousStart = startDate.AddDays(-periodDays);
                var previousPercentiles = GetSizePercentilesForPortfolio(portfolio, previousStart, previousEnd).ToList();

                return BuildFeatureSizePercentilesInfoDto(currentPercentiles, previousPercentiles, currentStart: startDate, currentEnd: endDate, previousStart: previousStart, previousEnd: previousEnd);
            }, logger);
        }

        public WipOverviewInfoDto GetWipOverviewInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting WIP Overview Info for Portfolio {PortfolioName} from {StartDate} to {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"WipOverviewInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var currentCount = GetInProgressFeaturesForPortfolio(portfolio, endDate).Count();
                var previousCount = GetInProgressFeaturesForPortfolio(portfolio, startDate).Count();
                return BuildWipOverviewInfoDto(currentCount, previousCount, endDate, startDate);
            }, logger);
        }

        public TotalWorkItemAgeInfoDto GetTotalWorkItemAgeInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Total Work Item Age Info for Portfolio {PortfolioName} from {StartDate} to {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"TotalWorkItemAgeInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var currentAge = GetTotalWorkItemAge(portfolio, endDate);
                var previousAge = GetTotalWorkItemAge(portfolio, startDate);
                return BuildTotalWorkItemAgeInfoDto(currentAge, previousAge, endDate, startDate);
            }, logger);
        }

        public PredictabilityScoreInfoDto GetPredictabilityScoreInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Predictability Score Info for Portfolio {PortfolioName} from {StartDate} to {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"PredictabilityScoreInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var currentScore = GetMultiItemForecastPredictabilityScoreForPortfolio(portfolio, startDate, endDate);
                var periodDays = (endDate.Date - startDate.Date).Days + 1;
                var previousEnd = startDate.AddDays(-1);
                var previousStart = startDate.AddDays(-periodDays);
                var previousScore = GetMultiItemForecastPredictabilityScoreForPortfolio(portfolio, previousStart, previousEnd);
                return BuildPredictabilityScoreInfoDto(currentScore.PredictabilityScore, previousScore.PredictabilityScore, startDate, endDate, previousStart, previousEnd);
            }, logger);
        }

        public CycleTimePercentilesInfoDto GetCycleTimePercentilesInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate, int? definitionId = null)
        {
            // Stryker disable once all: diagnostic log text is not behaviour
            logger.LogDebug("Getting Cycle Time Percentiles Info for Portfolio {PortfolioName} from {StartDate} to {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            var isNamed = definitionId is > 0;
            var cacheKey = isNamed
                ? $"CycleTimePercentilesInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}_Def_{definitionId}"
                : $"CycleTimePercentilesInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}";

            return Caches.Of(portfolio).GetOrCalculate(portfolio, cacheKey, () =>
            {
                var periodDays = (endDate.Date - startDate.Date).Days + 1;
                var previousEnd = startDate.AddDays(-1);
                var previousStart = startDate.AddDays(-periodDays);
                var percentilesBetween = PercentilesForInfo(portfolio, isNamed, definitionId);
                var currentPercentiles = percentilesBetween(startDate, endDate).ToList();
                var previousPercentiles = percentilesBetween(previousStart, previousEnd).ToList();
                return BuildCycleTimePercentilesInfoDto(currentPercentiles, previousPercentiles, startDate, endDate, previousStart, previousEnd);
            }, logger);
        }

        private Func<DateTime, DateTime, IEnumerable<PercentileValue>> PercentilesForInfo(Portfolio portfolio, bool isNamed, int? definitionId)
        {
            if (!isNamed)
            {
                return (startDate, endDate) => GetCycleTimePercentilesForPortfolio(portfolio, startDate, endDate);
            }

            var namedCycleTimesBetween = NamedCycleTimesBetween(portfolio, definitionId!.Value, CycleTimeItemsOf(portfolio));

            return (startDate, endDate) => PercentilesOrNone(namedCycleTimesBetween(startDate, endDate));
        }

        public FlowEfficiencyInfoDto GetFlowEfficiencyInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Flow Efficiency Info for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return Caches.Of(portfolio).GetOrCalculate(portfolio, $"FlowEfficiencyInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var candidateItems = ResolveCumulativeStateTimeCandidates(portfolio, startDate, endDate);
                var workflowStateOrder = BuildCumulativeWorkflowStateOrder(portfolio);
                var doingStateRows = CumulativeStateTimeCalculator.ComputeCumulativeStateTime(candidateItems, workflowStateOrder, endDate);

                return CumulativeStateTimeCalculator.ComputeFlowEfficiency(doingStateRows, portfolio.WaitStatesAsDisplayed(), portfolio.WaitStates.Count > 0);
            }, logger);
        }

        public void InvalidateUnitMetrics(Portfolio portfolio)
        {
            Caches.Of(portfolio).Drop(portfolio, logger);
        }

        private IEnumerable<Feature> GetFeaturesClosedInDateRange(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            var closedFeaturesOfPortfolio = featureRepository.DoneFeaturesOfPortfolio(portfolio.Id);

            return ClosedInDateRange(closedFeaturesOfPortfolio, startDate, endDate);
        }
    }
}