using HotChocolate;
using Lighthouse.Backend.Modules.Forecasting.Application;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    /// <summary>
    /// When the asked number of items will be done, and how many will be done by the target date. A part that was not asked
    /// for is empty, and the likelihood is null when there is nothing to read it off.
    /// </summary>
    [GraphQLName("ManualForecast")]
    public sealed record ManualForecastAnswer(
        IReadOnlyList<ItemForecastDate> Dates,
        IReadOnlyList<ItemCountForecastAnswer> ItemCounts,
        double? Likelihood,
        bool FilterApplied,
        string? ExcludedSummary,
        bool HasSufficientData)
    {
        public static ManualForecastAnswer Of(ManualForecast forecast) => new(
            [.. forecast.Dates.Select(ItemForecastDate.Of)],
            ItemCountForecastAnswer.ListOf(forecast.ItemCounts),
            forecast.Likelihood,
            forecast.FilterApplied,
            forecast.ExcludedSummary,
            forecast.HasSufficientData);
    }
}
