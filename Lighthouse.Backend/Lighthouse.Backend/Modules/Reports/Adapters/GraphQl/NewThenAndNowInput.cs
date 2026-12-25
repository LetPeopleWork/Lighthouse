namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    public sealed record NewThenAndNowInput(DateOnly ThenEndDate, int ThenLengthDays, int? NowLengthDays);
}
