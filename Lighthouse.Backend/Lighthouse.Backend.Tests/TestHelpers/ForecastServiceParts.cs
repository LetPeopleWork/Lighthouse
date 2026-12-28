using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// The shipped forecast classes put together around the collaborators a test chose, so a test does not have to
    /// know which of them reads what. A test that reads a log line hands in the logger of the class that writes it.
    /// </summary>
    internal static class ForecastServiceParts
    {
        public static ForecastService AForecastService(
            ILeafCapacityStore leafCapacityStore,
            IForecastThroughput forecastThroughput,
            IFeatureRepository featureRepository,
            IItemForecastStore itemForecastStore,
            IForecastInputFingerprintStore fingerprintStore,
            IWhatTheForecastWaitsFor whatTheForecastWaitsFor,
            ForecastSimulation simulation,
            TimeProvider timeProvider,
            IUnitReader unitReader,
            ILogger<ForecastInputGatherer>? inputsLogger = null,
            ILogger<SimulationRuns>? runsLogger = null)
            => new(
                featureRepository,
                itemForecastStore,
                fingerprintStore,
                unitReader,
                new ForecastInputGatherer(leafCapacityStore, forecastThroughput, whatTheForecastWaitsFor, simulation, inputsLogger ?? NullLogger<ForecastInputGatherer>.Instance),
                new SimulationRuns(simulation, timeProvider, runsLogger ?? NullLogger<SimulationRuns>.Instance),
                NullLogger<ForecastService>.Instance);

        public static HowManySimulation AHowManySimulation(ILeafUnitCreatedItems createdItems, ForecastSimulation simulation, TimeProvider timeProvider)
            => new(createdItems, simulation, timeProvider, NullLogger<HowManySimulation>.Instance);
    }
}
