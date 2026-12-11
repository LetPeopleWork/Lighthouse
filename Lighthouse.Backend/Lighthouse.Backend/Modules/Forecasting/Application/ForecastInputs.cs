using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>
    /// Everything one Portfolio forecast is about to hand the simulation, as the simulation would receive it.
    /// Two runs handed equal inputs compute the same forecast, randomness aside, so the second need not run.
    /// </summary>
    /// <param name="Today">The instance day the forecast counts from.</param>
    /// <param name="Limits">How many runs, how far each may go, and how many at once.</param>
    /// <param name="FeaturesInForecastOrder">The Features simulated, in the order their Teams work on them.</param>
    /// <param name="ThroughputByTeam">Per Team the forecast reads, the throughput and chip status it is handed.</param>
    /// <param name="FeatureWipByTeam">Per Team the forecast reads, how many Features it works on at once, from its leaf capacity.</param>
    /// <param name="Waits">What each Feature has to wait for before its work can begin.</param>
    public sealed record ForecastInputs(
        DateOnly Today,
        ForecastSimulationLimits Limits,
        IReadOnlyList<Feature> FeaturesInForecastOrder,
        IReadOnlyDictionary<int, ForecastThroughputStatus> ThroughputByTeam,
        IReadOnlyDictionary<int, FeatureWip> FeatureWipByTeam,
        ForecastWaits Waits);
}
