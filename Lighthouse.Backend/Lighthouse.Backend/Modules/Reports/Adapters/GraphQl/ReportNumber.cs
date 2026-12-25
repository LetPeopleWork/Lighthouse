using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    public sealed record ReportNumber(string Number, double? Value, int? SampleSize, string? AbsentReason)
    {
        public static ReportNumber Of(string number, CapturedValue captured)
            => new(number, captured.Value, captured.SampleSize, captured.AbsentReason);
    }
}
