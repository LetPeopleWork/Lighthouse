using System.Diagnostics;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    public class ForecastService(
        IFeatureRepository featureRepository,
        IItemForecastStore itemForecastStore,
        IForecastInputFingerprintStore fingerprintStore,
        IUnitReader unitReader,
        ForecastInputGatherer inputs,
        SimulationRuns runs,
        ILogger<ForecastService> logger)
        : IForecastService
    {
        public async Task<WhenForecast> When(Team team, int remainingItems, ThroughputFilterMode mode = ThroughputFilterMode.RespectTeamSetting)
        {
            logger.LogDebug("Running Monte Carlo Forecast When for Team {TeamName} and {RemainingItems} items (mode {Mode}).", team.Name, remainingItems, mode);

            var fakeFeature = new Feature(team, remainingItems);
            var forecasts = new Dictionary<int, ItemForecast> { [fakeFeature.Id] = ItemForecast.None(fakeFeature.Id) };
            var teams = new Dictionary<int, Team> { [team.Id] = team };
            await runs.Simulate(await inputs.Gather([fakeFeature], forecasts, mode, teams, CancellationToken.None), forecasts, teams, CancellationToken.None);

            logger.LogDebug("Finished running Monte Carlo Forecast When for Team {TeamName} and {RemainingItems} items.", team.Name, remainingItems);

            return forecasts[fakeFeature.Id].Completion();
        }

        /// <summary>
        /// A stop asked for while the runs are going ends the forecast between two runs: the cancellation
        /// leaves before anything is saved, so the Features keep the forecast they already had rather than
        /// one built from part of the runs.
        ///
        /// When everything the simulation would be handed matches what the Portfolio recorded after its last
        /// computed forecast, the forecasts it already has are the ones this run would produce, so nothing runs
        /// and nothing is written.
        ///
        /// Otherwise the recorded inputs are swapped for a mark of this run before the new forecasts are saved,
        /// so that until the caller records what they were computed from, no round can take them for current.
        /// </summary>
        public async Task<ForecastRunOutcome> UpdateForecastsForPortfolio(Portfolio portfolio, DateOnly instanceDay, CancellationToken cancellationToken = default)
        {
            var recorded = await fingerprintStore.Read(UnitId.ForPortfolio(portfolio.Id), cancellationToken);
            var everyTeam = unitReader.AllTeams().ToDictionary(team => team.Id);
            var teams = ForecastInputGatherer.TeamsOfTheUnits(Feature.LeafUnitIdsOf(featureRepository.FeaturesOfUpperUnit(portfolio.Id)), everyTeam);

            logger.LogInformation("Running Monte Carlo Forecast for all Features with involved of teams {Teams}", string.Join(',', teams.Select(t => t.Name)));

            var gatherStart = Stopwatch.GetTimestamp();
            var features = TheFeaturesWorkedOnBy(teams);

            logger.LogDebug("Features that are being forecasted: {Features}", string.Join(",", features.Select(f => f.Name)));

            var forecasts = await itemForecastStore.ForecastsToReplace([.. features.Select(feature => feature.Id)], cancellationToken);
            var gathered = await inputs.Gather(features, forecasts, ThroughputFilterMode.RespectTeamSetting, everyTeam, cancellationToken);
            var fresh = inputs.FingerprintOf(gathered, instanceDay, portfolio);
            var gatherMs = MillisecondsSince(gatherStart);

            if (IsUnchangedSinceRecorded(fresh, recorded))
            {
                logger.LogInformation("Forecast inputs of Portfolio {Portfolio} are unchanged since its last forecast, so its forecasts stand", portfolio.Name);
                return new ForecastRunOutcome.ConfirmedUnchanged(features.Select(f => f.Id).ToList()) { GatherMs = gatherMs };
            }

            var simulateStart = Stopwatch.GetTimestamp();
            await runs.Simulate(gathered, forecasts, everyTeam, cancellationToken);
            var simulateMs = MillisecondsSince(simulateStart);

            var saveStart = Stopwatch.GetTimestamp();
            var runMark = await fingerprintStore.TryMarkRunning(UnitId.ForPortfolio(portfolio.Id), recorded, cancellationToken);
            await itemForecastStore.SaveReplaced(cancellationToken);

            return new ForecastRunOutcome.Computed(runMark, fresh) { GatherMs = gatherMs, SimulateMs = simulateMs, SaveMs = MillisecondsSince(saveStart) };
        }

        private static long MillisecondsSince(long start) => (long)Stopwatch.GetElapsedTime(start).TotalMilliseconds;

        private static bool IsUnchangedSinceRecorded(string? fresh, string? recorded)
            => fresh is not null && string.Equals(fresh, recorded, StringComparison.Ordinal);

        private List<Feature> TheFeaturesWorkedOnBy(List<Team> teams)
        {
            var teamIds = teams.Select(team => team.Id).ToList();

            return featureRepository.FeaturesWorkedOnBy(teamIds).ToList();
        }
    }
}
