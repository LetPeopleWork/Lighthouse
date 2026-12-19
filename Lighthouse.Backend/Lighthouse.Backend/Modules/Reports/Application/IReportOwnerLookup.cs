using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    /// <summary>What the Reports module needs to know about an owner it does not own: that it exists, its name, and how far back it keeps finished items.</summary>
    public sealed record ReportOwnerFacts(string Name, int DoneItemsCutoffDays);

    /// <summary>One owner as a list of every owner needs it: its unit, name, and how far back it keeps finished items.</summary>
    public sealed record ReportOwnerRow(ReportOwner Owner, string Name, int DoneItemsCutoffDays);

    public interface IReportOwnerLookup
    {
        ReportOwnerFacts? Find(ReportOwner owner);

        IReadOnlyList<ReportOwnerRow> All();

        /// <summary>
        /// The upper unit a number names, on whichever level it sits, for a caller that knows only the number. Upper units
        /// of every level share one number counter. A number no upper unit has names a unit that is not found.
        /// </summary>
        ReportOwner UpperUnitNumbered(int number);

        /// <summary>The owner numbered so on exactly this level, or null when no unit of that level has the number: never a unit of another level.</summary>
        ReportOwner? OnLevel(LevelId level, int number);
    }
}
