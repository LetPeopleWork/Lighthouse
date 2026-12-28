using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    public sealed record GatheredForecastInputs(
        List<Feature> Features,
        Dictionary<int, ForecastSample> SampleByTeam,
        Dictionary<int, ForecastThroughputStatus> ChipStatusByTeam,
        Dictionary<int, FeatureWip> FeatureWipByTeam,
        ForecastWaits Waits);
}
