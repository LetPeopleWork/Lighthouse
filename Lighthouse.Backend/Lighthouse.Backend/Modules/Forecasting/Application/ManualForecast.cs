namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>
    /// When a number of items will be done and how many will be done by a day. The likelihood is null when there is
    /// nothing to read it off, because 0 would claim that it is certain to fail.
    /// </summary>
    public sealed record ManualForecast(
        IReadOnlyList<ForecastDate> Dates,
        IReadOnlyList<ItemCountForecast> ItemCounts,
        double? Likelihood,
        bool FilterApplied,
        string? ExcludedSummary,
        bool HasSufficientData)
    {
        public static ManualForecast NothingAsked { get; } = new([], [], null, false, null, true);
    }
}
