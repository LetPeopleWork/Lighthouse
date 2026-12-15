using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// What the rows of a Feature list need besides the Features themselves: the stored forecast of every asked Feature,
    /// the blackout periods that fall inside those forecasts, and the names of the leaf units that hold the work.
    /// </summary>
    public sealed record FeatureForecastContext(
        IReadOnlyDictionary<int, ItemForecast> Forecasts,
        IReadOnlyList<BlackoutPeriod> BlackoutPeriods,
        UnitNames UnitNames);
}
