namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>What a caller asks a report to look like. A member that is null was not named, which is no wish to change it.</summary>
    public sealed record ReportLayoutChoice(IReadOnlyList<AskedSection>? Sections, ReportNotesChoice? NotesInPdf = null)
    {
        public static ReportLayoutChoice NotNamed { get; } = new(Sections: null);

        /// <summary>The days and charts asked of a metrics report.</summary>
        public AskedMetricsReport? Metrics { get; init; }
    }
}
