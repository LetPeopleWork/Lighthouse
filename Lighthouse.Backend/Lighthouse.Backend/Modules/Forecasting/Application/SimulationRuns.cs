using System.Collections.Concurrent;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    public class SimulationRuns(
        ForecastSimulation simulation,
        TimeProvider timeProvider,
        ILogger<SimulationRuns> logger)
    {
        private readonly IDrawStreamFactory drawStreamFactory = simulation.Draws;

        private readonly ForecastSimulationLimits limits = simulation.Limits;

        private DateTime CreationInstant() => timeProvider.GetUtcNow().UtcDateTime;

        public async Task Simulate(GatheredForecastInputs gathered, IReadOnlyDictionary<int, ItemForecast> forecasts, IReadOnlyDictionary<int, Team> everyTeam, CancellationToken cancellationToken)
        {
            var simulationResults = InitializeSimulationResults(gathered.Features, everyTeam);
            var draws = drawStreamFactory.ForOneRun();

            // The runs follow whoever started the forecast: a background round keeps them on its own threads, and
            // a forecast asked for from a page hands them to the shared pool, so the request thread is let go.
            var startForecasts = await Task.Factory.StartNew(
                () => RunMonteCarloSimulation(simulationResults, gathered.SampleByTeam, gathered.FeatureWipByTeam, gathered.Waits, draws, cancellationToken),
                cancellationToken,
                TaskCreationOptions.DenyChildAttach,
                TaskScheduler.Current);

            UpdateFeatureForecasts(gathered.Features, forecasts, simulationResults, gathered.ChipStatusByTeam, startForecasts, CreationInstant());
        }

        /// <summary>
        /// Every Team is simulated on one shared day counter, one run at a time. Each Team still draws its
        /// own delivery from its own measured history and works on its own rows; what they share is time,
        /// which is the only thing that makes "has the Feature waited on finished yet?" a question with an
        /// answer at all.
        /// </summary>
        private Dictionary<Feature, List<StartForecast>> RunMonteCarloSimulation(
            List<SimulationResult> simulationResults,
            Dictionary<int, ForecastSample> sampleByTeam,
            Dictionary<int, FeatureWip> featureWipByTeam,
            ForecastWaits waits,
            IDrawStream draws,
            CancellationToken cancellationToken)
        {
            var plan = ForecastRunPlan.For(simulationResults, sampleByTeam, featureWipByTeam, waits);

            if (plan.RowCount == 0)
            {
                return [];
            }

            var oneRun = new SimulatedRun(plan, draws, limits.MostDaysOneSimulatedRunMayCover);
            var workersThatRanThem = new ConcurrentBag<OneWorkersShareOfTheRuns>();

            var howTheRunsAreSpread = new ParallelOptions
            {
                MaxDegreeOfParallelism = limits.MostRunsAtOnce,
                CancellationToken = cancellationToken,
                TaskScheduler = TaskScheduler.Current,
            };

            Parallel.For(
                0,
                limits.Trials,
                howTheRunsAreSpread,
                () => new OneWorkersShareOfTheRuns(plan),
                (trial, _, share) =>
                {
                    share.CarryOut(oneRun, trial);
                    return share;
                },
                workersThatRanThem.Add);

            var shares = workersThatRanThem.ToList();

            RecordTheDaysEachRowFinishedOn(plan, shares, limits.Trials);

            var whatWentWrong = WhatTheRunsCouldNotFinish.AllOf(shares.Select(share => share.WhatWentWrong));

            ReportTheRunsThatCouldNotFinish(whatWentWrong);
            ReportTheRunsThatReachedTheHorizon(whatWentWrong);

            return TheDaysWorkBeganOn(plan, shares, limits.Trials, CreationInstant());
        }

        /// <summary>
        /// The start distributions, at both grains, added up once after every run is over - the same pass
        /// and the same arithmetic the finished days get.
        ///
        /// The Feature-grain row is the one the run observed rather than one computed from the per-team
        /// rows beside it. Computing it would mean combining those marginals, which can only be done by
        /// assuming the teams move independently; a Feature whose teams both wait on the same upstream
        /// work is precisely where that is false, and is also the case anyone looks at a start date for.
        ///
        /// Every run counts towards a start, including the ones in which work never began, so a Feature
        /// stuck behind one that never finishes reads as starting beyond the horizon in those runs.
        /// </summary>
        private static Dictionary<Feature, List<StartForecast>> TheDaysWorkBeganOn(ForecastRunPlan plan, List<OneWorkersShareOfTheRuns> shares, int runs, DateTime creationTime)
        {
            var byRow = DayCounts.EmptyPer(plan.RowCount);
            var byFeature = DayCounts.EmptyPer(plan.FeatureCount);

            foreach (var recorded in shares.Select(share => share.Recordings))
            {
                recorded.AddRowStartsInto(byRow);
                recorded.AddFeatureStartsInto(byFeature);
            }

            var startForecasts = new Dictionary<Feature, List<StartForecast>>();

            for (var row = 0; row < plan.RowCount; row++)
            {
                if (plan.RowAt(row).Feature is { } feature)
                {
                    TheStartForecastsOf(startForecasts, feature).Add(new StartForecast(InDayOrder(byRow[row]), plan.RowAt(row).Team, runs, creationTime));
                }
            }

            for (var featureIndex = 0; featureIndex < plan.FeatureCount; featureIndex++)
            {
                var feature = plan.FeatureAt(featureIndex);
                TheStartForecastsOf(startForecasts, feature).Add(new StartForecast(InDayOrder(byFeature[featureIndex]), null, runs, creationTime));
            }

            return startForecasts;
        }

        private static List<StartForecast> TheStartForecastsOf(Dictionary<Feature, List<StartForecast>> startForecasts, Feature feature)
        {
            if (!startForecasts.TryGetValue(feature, out var ofThisFeature))
            {
                ofThisFeature = [];
                startForecasts[feature] = ofThisFeature;
            }

            return ofThisFeature;
        }

        private static Dictionary<int, int> InDayOrder(Dictionary<int, int> days)
            => days.OrderBy(day => day.Key).ToDictionary(day => day.Key, day => day.Value);

        /// <summary>
        /// Added up once, after every run is over. Counts add up the same whichever worker's share is taken
        /// first, and the days are written out in order, so how the work happened to be split between workers
        /// leaves no trace in what comes out. Every run covers every row, so each row was simulated as many
        /// times as there were runs, whether or not those runs finished it.
        /// </summary>
        private static void RecordTheDaysEachRowFinishedOn(ForecastRunPlan plan, List<OneWorkersShareOfTheRuns> shares, int runs)
        {
            var total = DayCounts.EmptyPer(plan.RowCount);

            foreach (var share in shares)
            {
                share.Recordings.AddInto(total);
            }

            for (var row = 0; row < plan.RowCount; row++)
            {
                plan.RowAt(row).RunsSimulated = runs;

                foreach (var day in total[row].OrderBy(finished => finished.Key))
                {
                    plan.RowAt(row).SimulationResults[day.Key] = day.Value;
                }
            }
        }

        /// <summary>
        /// A run reaches an end because the waits it was handed lead somewhere: whatever still has work has
        /// something at the front of it that is waiting for nothing. That is a property of the decision that
        /// produced them, not of this loop, and if it is ever broken this loop would otherwise spend a
        /// background thread forever with nothing anywhere saying why. So it stops, and says so.
        /// </summary>
        private void ReportTheRunsThatCouldNotFinish(WhatTheRunsCouldNotFinish whatWentWrong)
        {
            if (whatWentWrong.RunsGivenUpOn == 0)
            {
                return;
            }

            logger.LogError(
                "Abandoned {Trials} simulated runs for teams {Teams}: every Feature with work left was waiting on one that had not finished, which can only happen if the Features are waiting on each other in a circle. Those runs count as beyond the horizon for those Features",
                whatWentWrong.RunsGivenUpOn,
                string.Join(", ", whatWentWrong.TeamsCaughtInACircle));
        }

        /// <summary>
        /// Work that would take longer than the horizon is an ordinary answer, not a fault: those runs count
        /// towards every percentile and read as beyond the horizon. So the count is only worth a Debug line.
        /// </summary>
        private void ReportTheRunsThatReachedTheHorizon(WhatTheRunsCouldNotFinish whatWentWrong)
        {
            if (whatWentWrong.RunsThatReachedTheHorizon == 0)
            {
                return;
            }

            logger.LogDebug(
                "{Trials} simulated runs reached the horizon of {Days} simulated days without finishing and count as beyond the horizon",
                whatWentWrong.RunsThatReachedTheHorizon,
                limits.MostDaysOneSimulatedRunMayCover);
        }

        private static void UpdateFeatureForecasts(
            IEnumerable<Feature> features,
            IReadOnlyDictionary<int, ItemForecast> forecasts,
            List<SimulationResult> simulationResults,
            Dictionary<int, ForecastThroughputStatus> chipStatusByTeam,
            Dictionary<Feature, List<StartForecast>> startForecasts,
            DateTime creationTime)
        {
            foreach (var feature in features)
            {
                var forecast = forecasts[feature.Id];

                // Every Feature being forecast has its start distributions rewritten, including the ones
                // the run admitted no row for. Left alone they would go on reporting the last run that
                // did have them, which is a date from a world that no longer exists.
                forecast.ReplaceStarts(startForecasts.TryGetValue(feature, out var ofThisFeature) ? ofThisFeature : []);

                var simulationResultsForFeature = simulationResults
                    .Where(x => x.Feature == feature).ToList();

                if (simulationResultsForFeature.Count < 1)
                {
                    var simulationResult = new SimulationResult();
                    simulationResult.SimulationResults.Add(0, 0);
                    simulationResultsForFeature.Add(simulationResult);
                }

                var featureForecasts = simulationResultsForFeature.Select(r => CreateWhenForecastForSimulationResult(r, chipStatusByTeam, creationTime));
                forecast.ReplaceCompletion(featureForecasts);
            }
        }

        private static WhenForecast CreateWhenForecastForSimulationResult(SimulationResult simulationResult, Dictionary<int, ForecastThroughputStatus> chipStatusByTeam, DateTime creationTime)
        {
            var forecast = new WhenForecast(simulationResult, creationTime);
            if (simulationResult.Team is { } team && chipStatusByTeam.TryGetValue(team.Id, out var status))
            {
                forecast.FilterApplied = status.FilterApplied;
                forecast.ExcludedSummary = status.ExcludedSummary;
                forecast.HasSufficientData = status.HasSufficientData;
            }
            return forecast;
        }

        private static List<SimulationResult> InitializeSimulationResults(IEnumerable<Feature> features, IReadOnlyDictionary<int, Team> teams)
        {
            var simulationResults = new List<SimulationResult>();

            foreach (var feature in features)
            {
                foreach (var featureWork in feature.FeatureWork.Where(fw => fw.RemainingWorkItems > 0))
                {
                    simulationResults.Add(new SimulationResult(teams[featureWork.TeamId], feature, featureWork.RemainingWorkItems));
                }
            }

            return simulationResults;
        }
    }
}
