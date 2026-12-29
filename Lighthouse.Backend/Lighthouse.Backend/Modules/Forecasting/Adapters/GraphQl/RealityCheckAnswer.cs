using HotChocolate;
using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    /// <summary>The reality check as the schema shows it. The unit is the one the question names, so it is not repeated.</summary>
    [GraphQLName("RealityCheck")]
    public sealed record RealityCheckAnswer(
        DateOnly AnchorDate,
        IReadOnlyList<int> StandardWindowDays,
        IReadOnlyList<int> SampledWindowDays,
        IReadOnlyList<int> SampledHorizonDays,
        IReadOnlyList<int> ConfidenceLevels,
        int MinimumActiveDays,
        bool FilterApplied,
        string? ExcludedSummary,
        RealityCheckDenominator Denominator,
        RealityCheckSoundWindow SoundWindow,
        IReadOnlyList<RealityCheckLevelCoverage> LevelCoverage,
        IReadOnlyList<RealityCheckScoredPeriod> ScoredPeriods,
        IReadOnlyList<RealityCheckCell> Cells)
    {
        public static RealityCheckAnswer Of(RealityCheckResultDto check) => new(
            check.AnchorDate,
            check.StandardWindowDays,
            check.SampledWindowDays,
            check.SampledHorizonDays,
            check.ConfidenceLevels,
            check.MinimumActiveDays,
            check.FilterApplied,
            check.ExcludedSummary,
            new RealityCheckDenominator(check.Denominator.RunsAttempted, check.Denominator.RunsEvaluated, check.Denominator.LevelsPerRun, check.Denominator.ScoresEvaluated),
            SoundWindowOf(check.SoundWindow),
            [.. check.LevelCoverage.Select(line => new RealityCheckLevelCoverage(line.ConfidenceLevel, line.HeldCount, line.ExpectedHeldCount, RealityCheckReadings.Of(line.Reading)))],
            [.. check.ScoredPeriods.Select(period => new RealityCheckScoredPeriod(period.HorizonDays, period.ScoredPeriodStart, period.ScoredPeriodEnd, period.ActualCompleted))],
            [.. check.Cells.Select(CellOf)]);

        private static RealityCheckSoundWindow SoundWindowOf(RealityCheckSoundWindowDto window) => new(
            window.SoundWindowDays,
            window.UnevaluatedWindowDays,
            RealityCheckReadings.Of(window.Determination),
            window.CurrentSettingDays,
            window.CurrentSettingWasTested,
            RealityCheckReadings.Of(window.CurrentSettingStanding),
            window.CurrentSettingNotTestedReason is { } reason ? RealityCheckReadings.Of(reason) : null);

        private static RealityCheckCell CellOf(RealityCheckCellDto cell) => new(
            cell.HorizonDays,
            cell.SamplingWindowDays,
            cell.ScoredPeriodStart,
            cell.ScoredPeriodEnd,
            cell.HistoryWindowStart,
            cell.HistoryWindowEnd,
            new RealityCheckSufficiency(cell.Sufficiency.IsSufficient, RealityCheckReadings.Of(cell.Sufficiency.Reason), cell.Sufficiency.DaysWithCompletedWork),
            cell.Forecast?.Select(level => new RealityCheckForecast(level.Probability, level.Value)).ToList(),
            cell.ActualCompleted,
            cell.Outcome is { } outcome ? RealityCheckReadings.Of(outcome) : null,
            cell.LevelOutcomes?.Select(level => new RealityCheckLevelOutcome(level.ConfidenceLevel, level.ForecastValue, level.Held)).ToList());
    }

    public sealed record RealityCheckDenominator(int RunsAttempted, int RunsEvaluated, int LevelsPerRun, int ScoresEvaluated);

    public sealed record RealityCheckSoundWindow(
        IReadOnlyList<int> SoundWindowDays,
        IReadOnlyList<int> UnevaluatedWindowDays,
        Determination Determination,
        int CurrentSettingDays,
        bool CurrentSettingWasTested,
        CurrentSettingStanding CurrentSettingStanding,
        NotTestedReason? CurrentSettingNotTestedReason);

    public sealed record RealityCheckLevelCoverage(int ConfidenceLevel, int HeldCount, double ExpectedHeldCount, LevelReading Reading);

    public sealed record RealityCheckScoredPeriod(int HorizonDays, DateOnly ScoredPeriodStart, DateOnly ScoredPeriodEnd, int ActualCompleted);

    public sealed record RealityCheckCell(
        int HorizonDays,
        int SamplingWindowDays,
        DateOnly ScoredPeriodStart,
        DateOnly ScoredPeriodEnd,
        DateOnly HistoryWindowStart,
        DateOnly HistoryWindowEnd,
        RealityCheckSufficiency Sufficiency,
        IReadOnlyList<RealityCheckForecast>? Forecast,
        int? ActualCompleted,
        CellOutcome? Outcome,
        IReadOnlyList<RealityCheckLevelOutcome>? LevelOutcomes);

    public sealed record RealityCheckSufficiency(bool IsSufficient, SufficiencyReason Reason, int DaysWithCompletedWork);

    public sealed record RealityCheckForecast(int Probability, int Value);

    public sealed record RealityCheckLevelOutcome(int ConfidenceLevel, int ForecastValue, bool Held);
}
