using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>Gathers, once for the Features a list shows, the forecasts, blackout days and unit names its rows need.</summary>
    public interface IFeatureForecastContext
    {
        Task<FeatureForecastContext> OfFeatures(IReadOnlyCollection<Feature> features, ForecastParts parts);
    }
}
