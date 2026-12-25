namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>Only read to refuse a Now that is not as long as Then; Now's length is never written.</summary>
    public sealed record ReportEditThenAndNowInput(int? NowLengthDays);
}
