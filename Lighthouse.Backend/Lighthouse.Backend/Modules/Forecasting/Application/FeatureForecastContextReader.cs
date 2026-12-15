using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    public class FeatureForecastContextReader(
        IItemForecastReader itemForecasts,
        IBlackoutPeriodService blackoutPeriodService,
        IUnitReader unitReader,
        ILighthouseClock clock) : IFeatureForecastContext
    {
        public async Task<FeatureForecastContext> OfFeatures(IReadOnlyCollection<Feature> features, ForecastParts parts)
        {
            var forecasts = await itemForecasts.ForecastsOf([.. features.Select(feature => feature.Id)], parts);
            var windowStart = clock.TodayAsUtcMidnight;
            var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(
                windowStart, FeatureForecastWindow.EndFor(windowStart, forecasts.Values));
            var unitNames = unitReader.NamesOf(Feature.LeafUnitIdsOf(features));

            return new FeatureForecastContext(forecasts, blackoutPeriods, unitNames);
        }
    }
}
