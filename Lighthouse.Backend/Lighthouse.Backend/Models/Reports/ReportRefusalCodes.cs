namespace Lighthouse.Backend.Models.Reports
{
    /// <summary>The codes a refused report request names. Clients match on them, so each one, once shipped, keeps its spelling.</summary>
    public static class ReportRefusalCodes
    {
        public const string NameMissing = "name-missing";

        public const string NameTooLong = "name-too-long";

        public const string TemplateNotSupported = "template-not-supported";

        public const string ThenTooShort = "then-too-short";

        public const string ThenTooLong = "then-too-long";

        public const string ThenEndsInTheFuture = "then-ends-in-the-future";

        public const string ThenBeforeCutoff = "then-before-cutoff";

        public const string NowTooShort = "now-too-short";

        public const string NowTooLong = "now-too-long";

        public const string NowBeforeCutoff = "now-before-cutoff";

        public const string NowLengthDiffersFromThen = "now-length-differs-from-then";

        public const string NoMetricShown = "no-metric-shown";

        public const string UnknownMetric = "unknown-metric";

        public const string DuplicateMetric = "duplicate-metric";

        public const string MetricNotCaptured = "metric-not-captured";

        public const string NoNumberShown = "no-number-shown";

        public const string UnknownNumber = "unknown-number";

        public const string UnknownSection = "unknown-section";

        public const string DuplicateSection = "duplicate-section";

        public const string NoSection = "no-section";

        public const string UnknownChart = "unknown-chart";

        public const string ChartNotOnThisLevel = "chart-not-on-this-level";

        public const string RangeOutOfBounds = "range-out-of-bounds";

        public const string SettingNotOnThisChart = "setting-not-on-this-chart";

        public const string UnknownSelection = "unknown-selection";

        public const string PercentileOutOfBounds = "percentile-out-of-bounds";

        public const string NothingSelected = "nothing-selected";

        public const string TitleTooLong = "title-too-long";

        public const string SectionShowsNothing = "section-shows-nothing";

        public const string ChartHasNoList = "chart-has-no-list";

        public const string UnknownColumn = "unknown-column";

        public const string OrderByColumnNotShown = "order-by-column-not-shown";

        public const string CountOutOfBounds = "count-out-of-bounds";

        public const string ReportCapReached = "report-cap-reached";

        public const string NotAdmin = "not-admin";

        public const string OwnerNotFound = "owner-not-found";

        public const string NotSaved = "not-saved";

        public const string NoteTextMissing = "note-text-missing";

        public const string NoteTextTooLong = "note-text-too-long";

        public const string NoteAuthorUnknown = "note-author-unknown";

        public const string NoteNotYours = "note-not-yours";

        /// <summary>Not a refusal: a report removed before the run reached it, answered as removed but never counted as this run's deletion.</summary>
        public const string AlreadyGone = "already-gone";

        /// <summary>A window refused for reaching before the owner's kept history; its answer also names the first day that history holds.</summary>
        public static bool NamesEarliestStart(string? code) => code is ThenBeforeCutoff or NowBeforeCutoff;
    }
}
