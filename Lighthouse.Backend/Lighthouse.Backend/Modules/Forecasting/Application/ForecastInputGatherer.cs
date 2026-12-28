using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    public class ForecastInputGatherer(
        ILeafCapacityStore leafCapacityStore,
        IForecastThroughput forecastThroughput,
        IWhatTheForecastWaitsFor whatTheForecastWaitsFor,
        ForecastSimulation simulation,
        ILogger<ForecastInputGatherer> logger)
    {
        private readonly ForecastSimulationLimits limits = simulation.Limits;

        public async Task<GatheredForecastInputs> Gather(List<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts, ThroughputFilterMode mode, IReadOnlyDictionary<int, Team> everyTeam, CancellationToken cancellationToken)
        {
            var (sampleByTeam, chipStatusByTeam, featureWipByTeam) = await InitializeThroughputPerTeam(features, mode, everyTeam, cancellationToken);

            return new GatheredForecastInputs(features, sampleByTeam, chipStatusByTeam, featureWipByTeam, whatTheForecastWaitsFor.Of(features, forecasts));
        }

        /// <summary>
        /// A fingerprint is only ever a reason to skip work, so one that cannot be taken means the forecast
        /// computes, with nothing to record afterwards; the forecast itself must not fail over it.
        /// </summary>
        public string? FingerprintOf(GatheredForecastInputs gathered, DateOnly instanceDay, Portfolio portfolio)
        {
            try
            {
                return ForecastInputFingerprint.Of(new ForecastInputs(instanceDay, limits, gathered.Features, gathered.ChipStatusByTeam, gathered.FeatureWipByTeam, gathered.Waits));
            }
            // Whatever went wrong, the cost is only a forecast computed in full, and the forecast must not fail over it.
#pragma warning disable CA1031
            catch (Exception e)
#pragma warning restore CA1031
            {
                logger.LogWarning(e, "Could not fingerprint the forecast inputs of Portfolio {Portfolio}, so it is forecast in full", portfolio.Name);
                return null;
            }
        }

        public static List<Team> TeamsOfTheUnits(IEnumerable<int> unitIds, IReadOnlyDictionary<int, Team> everyTeam)
            => [.. unitIds.Where(everyTeam.ContainsKey).Select(unitId => everyTeam[unitId])];

        /// <summary>
        /// Every Team's window, filter rules and Feature WIP come from its leaf capacity in Forecasting, never from the
        /// Team's own columns, which are kept only for a rollback to the previous release.
        /// </summary>
        private async Task<(Dictionary<int, ForecastSample> SampleByTeam, Dictionary<int, ForecastThroughputStatus> ChipStatusByTeam, Dictionary<int, FeatureWip> FeatureWipByTeam)> InitializeThroughputPerTeam(
            IEnumerable<Feature> features, ThroughputFilterMode mode, IReadOnlyDictionary<int, Team> everyTeam, CancellationToken cancellationToken)
        {
            var teams = TeamsOfTheUnits(Feature.LeafUnitIdsOf(features), everyTeam);
            var sampleByTeam = new Dictionary<int, ForecastSample>();
            var chipStatusByTeam = new Dictionary<int, ForecastThroughputStatus>();
            var featureWipByTeam = new Dictionary<int, FeatureWip>();

            foreach (var team in teams)
            {
                var capacity = await leafCapacityStore.ForTeam(UnitId.ForTeam(team.Id), cancellationToken);
                var status = forecastThroughput.StatusOf(team, capacity.ForecastWindowOn, mode);
                chipStatusByTeam[team.Id] = status;
                featureWipByTeam[team.Id] = FeatureWip.CarriedOverFrom(capacity.FeatureWip);

                var sample = new ForecastSample(status.Throughput.CountPerDay);

                if (sample.Total > 0)
                {
                    sampleByTeam[team.Id] = sample;
                }
            }

            return (sampleByTeam, chipStatusByTeam, featureWipByTeam);
        }
    }
}
