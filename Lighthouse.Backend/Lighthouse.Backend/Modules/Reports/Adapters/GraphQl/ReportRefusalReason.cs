namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    public enum ReportRefusalReason
    {
        NameMissing,
        NameTooLong,
        TemplateNotSupported,
        ThenTooShort,
        ThenTooLong,
        ThenEndsInTheFuture,
        ThenBeforeCutoff,
        NowTooShort,
        NowTooLong,
        NowBeforeCutoff,
        NowLengthDiffersFromThen,
        NoMetricShown,
        UnknownMetric,
        DuplicateMetric,
        MetricNotCaptured,
        ReportCapReached,
        NotAdmin,
        OwnerNotFound,
        NotSaved,
        NoteTextMissing,
        NoteTextTooLong,
        NoteAuthorUnknown,
        NoteNotYours,
        AlreadyGone,
        NotFound,
        ChangedMeanwhile,
        NeedsPremium,
        TooMany,
    }

    public static class ReportRefusalReasons
    {
        /// <summary>A refusal code is the name of its member with the words joined by hyphens.</summary>
        public static ReportRefusalReason Of(string code)
            => Enum.Parse<ReportRefusalReason>(code.Replace("-", "", StringComparison.Ordinal), ignoreCase: true);
    }
}
