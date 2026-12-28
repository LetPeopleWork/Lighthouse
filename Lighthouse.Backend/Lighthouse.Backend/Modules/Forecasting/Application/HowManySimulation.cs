using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    public class HowManySimulation(
        ILeafUnitCreatedItems createdItems,
        ForecastSimulation simulation,
        TimeProvider timeProvider,
        ILogger<HowManySimulation> logger)
        : IHowManySimulation
    {
        // A how-many forecast is asked about a history and not about a Team, so every one draws from the same place.
        private const int NoTeam = 0;

        private const int TheOnlyDrawOfTheDay = 0;

        private readonly IDrawStreamFactory drawStreamFactory = simulation.Draws;

        private readonly ForecastSimulationLimits limits = simulation.Limits;

        private DateTime CreationInstant() => timeProvider.GetUtcNow().UtcDateTime;

        public HowManyForecast PredictWorkItemCreation(Team team, string[] workItemTypes, DateTime startDate, DateTime endDate, int daysToForecast)
        {
            logger.LogDebug("Predicting Work Item Creation for team {TeamName} in the next {Days} days for Work Items {WorkItems} based on the time from {Start} to {End}",
                team.Name, daysToForecast, string.Join(", ", workItemTypes), startDate, endDate);

            var createdItemsRunChart = createdItems.Of(team, workItemTypes, startDate, endDate);

            return HowMany(new ForecastSample(createdItemsRunChart.CountPerDay), daysToForecast);
        }

        public HowManyForecast HowMany(Throughput throughput, int days) => HowMany(new ForecastSample(throughput.CountPerDay), days);

        private HowManyForecast HowMany(ForecastSample sample, int days)
        {
            logger.LogDebug("Running Monte Carlo Forecast How Many for {Days} days.", days);

            var simulationResults = new Dictionary<int, int>();
            var draws = drawStreamFactory.ForOneRun();

            for (var trial = 0; trial < limits.Trials; trial++)
            {
                var simulatedThroughput = 0;
                for (var day = 0; day < days; day++)
                {
                    simulatedThroughput += sample.CountOnDay(draws.Draw(trial, NoTeam, day, TheOnlyDrawOfTheDay, sample.Days));
                }

                simulationResults[simulatedThroughput] = simulationResults.GetValueOrDefault(simulatedThroughput) + 1;
            }

            logger.LogDebug("Finished running Monte Carlo How Many for {Days} days.", days);

            return new HowManyForecast(simulationResults, days, CreationInstant());
        }
    }
}
