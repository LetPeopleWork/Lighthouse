using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    /// <summary>The instance's day and how far back the owner keeps finished items: every window a report computes is bounded by these two.</summary>
    public sealed record ReportCalendar(DateOnly Today, int DoneItemsCutoffDays);

    public interface IReportTemplate
    {
        string Key { get; }

        IReadOnlyList<string> MetricKeysFor(LevelRole ownerRole);

        /// <summary>The charts a report of this type can hold for a unit of this level; none for a type without charts.</summary>
        IReadOnlyList<string> ChartKeysFor(LevelRole ownerRole);

        /// <summary>Whether a report of this type is made for one unit at a time and never for several at once.</summary>
        bool IsForOneUnitOnly { get; }

        /// <summary>Every section this type of report can show, in the order a report that stores no sections shows them.</summary>
        IReadOnlyList<OfferedSection> OfferedSections();

        /// <summary>What a new report keeps on its row, or why it cannot be made.</summary>
        ReportOutcome<StoredReportContent> Freeze(ReportOwner owner, NewReport request, ReportLayoutChoice layout, ReportCalendar calendar);

        /// <summary>The report's row with the edit applied, leaving everything the edit may not change as it was stored.</summary>
        ReportOutcome<StoredReportContent> Edit(Report report, ReportEdit edit, ReportCalendar calendar);

        ReportRead Read(Report report, ReportCalendar calendar);

        /// <summary>How the report is put together, read from its row alone and without working out a number.</summary>
        ReportLayout Layout(Report report);

        ReportSummary Summarise(Report report, ReportCalendar calendar);
    }
}
