namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    public sealed record ReportRefusal(ReportRefusalReason Reason, DateOnly? EarliestStart)
    {
        public static ReportRefusal NotFound { get; } = new(ReportRefusalReason.NotFound, null);

        public static ReportRefusal ChangedMeanwhile { get; } = new(ReportRefusalReason.ChangedMeanwhile, null);

        public static ReportRefusal NeedsPremium { get; } = new(ReportRefusalReason.NeedsPremium, null);

        public static ReportRefusal TooMany { get; } = new(ReportRefusalReason.TooMany, null);

        /// <summary>An answer without a code is the one for something that is not there.</summary>
        public static ReportRefusal Of(string? code, DateOnly? earliestStart)
            => code is null ? NotFound : new(ReportRefusalReasons.Of(code), earliestStart);
    }
}
