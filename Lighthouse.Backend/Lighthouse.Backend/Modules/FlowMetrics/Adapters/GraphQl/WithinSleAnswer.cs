using HotChocolate;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The share of finished items within the Service Level Expectation, or why there is none.</summary>
    [GraphQLName("WithinSleShare")]
    public sealed record WithinSleAnswer(
        WithinSleAnswerVerdict Verdict,
        int ClosedCount,
        int WithinCount,
        int? SlePercentile,
        int? SleDays,
        [property: GraphQLDescription("Null unless the verdict is MEASURED.")] double? SharePercent,
        [property: GraphQLDescription("How many finished items it takes to measure a share.")] int MinimumClosed,
        MetricComparison Comparison)
    {
        public static WithinSleAnswer Of(WithinSleInfoDto share) => new(
            VerdictOf(share.Verdict),
            share.ClosedCount,
            share.WithinCount,
            share.SlePercentile,
            share.SleDays,
            share.SharePercent,
            share.MinimumClosed,
            MetricComparison.Of(share.Comparison));

#pragma warning disable CS8524 // Every named verdict has an arm, so a new one stops the build; an int cast outside the enum is no verdict.
        internal static WithinSleAnswerVerdict VerdictOf(WithinSleVerdict verdict) => verdict switch
        {
            WithinSleVerdict.NoSle => WithinSleAnswerVerdict.NoSle,
            WithinSleVerdict.TooFew => WithinSleAnswerVerdict.TooFew,
            WithinSleVerdict.Measured => WithinSleAnswerVerdict.Measured,
        };
#pragma warning restore CS8524
    }

    [GraphQLName("WithinSleVerdict")]
    public enum WithinSleAnswerVerdict
    {
        NoSle,
        TooFew,
        Measured,
    }
}
