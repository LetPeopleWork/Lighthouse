using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// What the rows of a Feature list need besides the Features themselves: the stored forecast of every asked Feature
    /// and the blackout periods that fall inside those forecasts.
    /// </summary>
    public sealed record FeatureForecastContext(
        IReadOnlyDictionary<int, ItemForecast> Forecasts,
        IReadOnlyList<BlackoutPeriod> BlackoutPeriods);
}
