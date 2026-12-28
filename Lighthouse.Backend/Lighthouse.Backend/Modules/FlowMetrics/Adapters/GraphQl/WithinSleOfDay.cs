using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public sealed record WithinSleOfDay(
        DateOnly RecordedAt,
        int Horizon,
        int ClosedCount,
        int WithinCount,
        int SlePercentile,
        int SleDays,
        WithinSleOrigin Origin,
        WithinSleAnswerVerdict Verdict,
        double? SharePercent)
    {
        public static WithinSleOfDay Of(WithinSleDayDto day) => new(
            day.RecordedAt,
            day.Horizon,
            day.ClosedCount,
            day.WithinCount,
            day.SlePercentile,
            day.SleDays,
            day.Origin.ToSchema(),
            WithinSleAnswer.VerdictOf(day.Verdict),
            day.SharePercent);
    }
}
