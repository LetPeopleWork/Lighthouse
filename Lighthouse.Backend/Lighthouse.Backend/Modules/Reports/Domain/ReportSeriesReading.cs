using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>How every owner's series turns a report window into the days the metrics services read.</summary>
    internal static class ReportSeriesReading
    {
        public static (DateTime Start, DateTime End) DaysOf(ReportWindow window)
            => (window.Start.ToDateTime(TimeOnly.MinValue), window.End.ToDateTime(TimeOnly.MinValue));
    }
}
