using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    public class ForecastRealityCheckService(
        IHowManySimulation howManySimulation,
        IUnitThroughput unitThroughput,
        IBlackoutPeriodService blackoutPeriodService,
        ILighthouseClock clock,
        ILeafCapacityStore leafCapacityStore,
        IForecastThroughput forecastThroughput,
        ILogger<ForecastRealityCheckService> logger)
        : IForecastRealityCheckService
    {
        private static readonly int[] StandardWindowDays = [14, 30, 60, 90];

        private static readonly int[] HorizonDays = [7, 14, 28, 56];

        private static readonly int[] ConfidenceLevels = [50, 70, 85, 95];

        public RealityCheckResultDto Run(Team team, ThroughputFilterMode mode)
        {
            logger.LogInformation("Reality check run for Team {TeamId} (filter override: {FilterOverride:l})", team.Id, FilterOverrideNamed(mode));

            var capacity = leafCapacityStore.ForTeam(UnitId.ForTeam(team.Id));
            var anchorDate = clock.Today;
            var sampledWindowDays = WindowsToSample(capacity);
            var periods = HorizonDays
                .Select(horizonDays => ScorePeriod(team, mode, anchorDate, horizonDays))
                .ToList();
            var cells = periods
                .SelectMany(period => sampledWindowDays.Select(samplingWindowDays => CheckOneWindow(team, mode, new CheckedWindow(period, samplingWindowDays))))
                .ToList();
            var denominator = CountWhatWasEvaluated(cells);

            var result = new RealityCheckResultDto(
                team.Id,
                team.Name,
                anchorDate,
                StandardWindowDays,
                sampledWindowDays,
                HorizonDays,
                ConfidenceLevels,
                ForecastDataSufficiencyPolicy.MinimumActiveDays,
                denominator,
                RealityCheckVerdictPolicy.SoundWindows(sampledWindowDays, cells, capacity.ThroughputHistoryDays, capacity.UseFixedDatesForThroughput),
                CoverageOfEachLevel(cells, denominator.RunsEvaluated),
                cells,
                [.. periods.Select(period => period.AsDto())]);
            var status = forecastThroughput.StatusOf(team, mode);

            return result with { FilterApplied = status.FilterApplied, ExcludedSummary = status.ExcludedSummary };
        }

#pragma warning disable CS8524 // Every named mode has its word, and a new one without a word still fails the build.
        private static string FilterOverrideNamed(ThroughputFilterMode mode) => mode switch
        {
            ThroughputFilterMode.ApplyFilter => "on",
            ThroughputFilterMode.SkipFilter => "off",
            ThroughputFilterMode.RespectTeamSetting => "none",
        };
#pragma warning restore CS8524

        // The Team's own setting is the window its forecasts actually use, so it is always among those checked,
        // even when it is not one of the standard lengths. A Team with no rolling window of its own adds nothing.
        private static List<int> WindowsToSample(LeafCapacityView capacity)
        {
            if (RealityCheckVerdictPolicy.WhyNotTested(capacity.ThroughputHistoryDays, capacity.UseFixedDatesForThroughput) is not null)
            {
                return [.. StandardWindowDays];
            }

            return [.. StandardWindowDays.Append(capacity.ThroughputHistoryDays).Distinct().Order()];
        }

        private ScoredPeriod ScorePeriod(Team team, ThroughputFilterMode mode, DateOnly anchorDate, int horizonDays)
        {
            // Both ends of a period are days inside it, so a horizon of H days ending today starts H - 1 days ago.
            var scoredPeriodStart = anchorDate.AddDays(-(horizonDays - 1));
            var periodStart = AsDateTime(scoredPeriodStart);
            var periodEnd = AsDateTime(anchorDate);

            // The scored period depends only on the horizon, so every sampling window shares this one read.
            var actualCompleted = unitThroughput.Of(team, periodStart, periodEnd, mode).Total;

            // Working days are counted after the day they start from, so counting from the day before the period
            // takes in its first day as well as its last.
            var forecastDays = blackoutPeriodService
                .GetEffectiveBlackoutDays(periodStart, periodEnd)
                .CountWorkingDays(periodStart.AddDays(-1), periodEnd);
            return new ScoredPeriod(horizonDays, scoredPeriodStart, anchorDate, forecastDays, actualCompleted);
        }

        private RealityCheckCellDto CheckOneWindow(Team team, ThroughputFilterMode mode, CheckedWindow window)
        {
            var history = unitThroughput.WithoutBlackoutDays(
                team, AsDateTime(window.HistoryStart), AsDateTime(window.HistoryEnd), mode);

            if (!ForecastDataSufficiencyPolicy.HasEnoughData(new ForecastSample(history.CountPerDay)))
            {
                return window.Unevaluable(SufficiencyReason.TooFewActiveDays, history.DaysWithThroughput);
            }

            var forecast = howManySimulation.HowMany(history, window.Period.ForecastDays);
            var levels = ConfidenceLevels
                .Select(level => new RealityCheckForecastDto(level, forecast.GetProbability(level)))
                .ToList();

            if (!RealityCheckVerdictPolicy.HasAReadingAtEveryLevel(levels))
            {
                return window.Unevaluable(SufficiencyReason.DegenerateForecast, history.DaysWithThroughput);
            }

            return window.Evaluated(levels, history.DaysWithThroughput);
        }

        private static RealityCheckDenominatorDto CountWhatWasEvaluated(List<RealityCheckCellDto> cells)
        {
            var runsEvaluated = cells.Count(cell => cell.Sufficiency.IsSufficient);

            return new RealityCheckDenominatorDto(cells.Count, runsEvaluated, ConfidenceLevels.Length, runsEvaluated * ConfidenceLevels.Length);
        }

        private static List<RealityCheckLevelCoverageDto> CoverageOfEachLevel(List<RealityCheckCellDto> cells, int runsEvaluated)
        {
            var heldOutcomes = cells
                .Where(cell => cell.Sufficiency.IsSufficient)
                .SelectMany(cell => cell.LevelOutcomes ?? [])
                .Where(outcome => outcome.Held)
                .ToList();

            return [.. ConfidenceLevels.Select(level => RealityCheckVerdictPolicy.Coverage(
                level, heldOutcomes.Count(outcome => outcome.ConfidenceLevel == level), runsEvaluated))];
        }

        private static DateTime AsDateTime(DateOnly day) => day.ToDateTime(TimeOnly.MinValue);

        private sealed record ScoredPeriod(int Horizon, DateOnly Start, DateOnly End, int ForecastDays, int ActualCompleted)
        {
            public RealityCheckScoredPeriodDto AsDto() => new(Horizon, Start, End, ActualCompleted);
        }

        // A sampling window learns from the days right before the period it is scored on and from none of that
        // period's own days, so its history ends the day before the period starts and holds exactly its length.
        private sealed record CheckedWindow(ScoredPeriod Period, int SamplingWindowDays)
        {
            public DateOnly HistoryStart => HistoryEnd.AddDays(-(SamplingWindowDays - 1));

            public DateOnly HistoryEnd => Period.Start.AddDays(-1);

            public RealityCheckCellDto Unevaluable(SufficiencyReason reason, int daysWithCompletedWork)
                => Cell(new RealityCheckSufficiencyDto(false, reason, daysWithCompletedWork), null, null, null, null);

            public RealityCheckCellDto Evaluated(List<RealityCheckForecastDto> forecast, int daysWithCompletedWork)
            {
                var actualCompleted = Period.ActualCompleted;
                var levelOutcomes = forecast
                    .Select(level => new RealityCheckLevelOutcomeDto(
                        level.Probability, level.Value, RealityCheckVerdictPolicy.Held(actualCompleted, level.Value)))
                    .ToList();

                return Cell(
                    new RealityCheckSufficiencyDto(true, SufficiencyReason.Sufficient, daysWithCompletedWork),
                    forecast,
                    actualCompleted,
                    RealityCheckVerdictPolicy.Outcome(actualCompleted, forecast),
                    levelOutcomes);
            }

            private RealityCheckCellDto Cell(
                RealityCheckSufficiencyDto sufficiency,
                List<RealityCheckForecastDto>? forecast,
                int? actualCompleted,
                CellOutcome? outcome,
                List<RealityCheckLevelOutcomeDto>? levelOutcomes)
                => new(
                    Period.Horizon,
                    SamplingWindowDays,
                    Period.Start,
                    Period.End,
                    HistoryStart,
                    HistoryEnd,
                    sufficiency,
                    forecast,
                    actualCompleted,
                    outcome,
                    levelOutcomes);
        }
    }
}
