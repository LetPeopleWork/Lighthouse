namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    public sealed record ReportRefusal(ReportRefusalReason Reason, DateOnly? EarliestStart)
    {
        /// <summary>An answer without a code is the one for something that is not there.</summary>
        public static ReportRefusal Of(string? code, DateOnly? earliestStart)
            => new(code is null ? ReportRefusalReason.NotFound : ReportRefusalReasons.Of(code), earliestStart);
    }
}
