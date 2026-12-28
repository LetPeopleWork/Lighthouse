namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>What a reader is told when the history over time refuses a request.</summary>
    public static class OverTimeRefusalSentences
    {
        public static string Sentence(this OverTimeRefusal refusal) => refusal switch
        {
            OverTimeRefusal.WindowIsInverted => "Start date must be before end date.",
            OverTimeRefusal.HorizonIsNotKept => "Horizon must be one of 30, 60 or 90 days.",
            OverTimeRefusal.MetricTypeIsUnsupported => "Unsupported process behavior metric type.",
            _ => throw new ArgumentOutOfRangeException(nameof(refusal), refusal, "Every over-time refusal needs its own sentence. Add the new refusal to OverTimeRefusalSentences."),
        };
    }
}
