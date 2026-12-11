using Lighthouse.Backend.Modules.Forecasting.Contracts;
using System.Diagnostics;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;
using NUnit.Framework;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.API.Integration.ForecastedStartDates
{
    /// <summary>
    /// How long the product's own forecast takes over fifty Features, at the number of simulated runs it
    /// ships with. Run by hand on one machine before the recorder is added and again after, and the two
    /// numbers written into the slice brief. AC-1.8's budget is the second within 110% of the first.
    ///
    /// The whole Epic was scoped on the premise that recording the day a Feature starts is nearly free,
    /// and this is the busiest loop in the product - the cheapness is reasoned, not measured, until this
    /// runs. If the budget is missed the shape changes rather than the feature dying: record the day for
    /// the top rows of each Team only, since the ones deep in the order have the least trustworthy start
    /// dates anyway.
    ///
    /// Deliberately not an assertion, for the reason the probe beside it in the dependency-aware slice
    /// gives: a wall clock recorded on one machine says nothing on another, and a bound checked in from
    /// somebody's laptop fails CI for something that is not a defect.
    /// </summary>
    [TestFixture]
    [Category("epic-6033-forecasted-start-dates")]
    [Category("slice-01")]
    public class StartForecastWallClockProbe
    {
        private const int Features = 50;

        private const int Teams = 5;

        private const int RemainingItemsPerFeature = 12;

        private const int RunsPerMeasurement = 3;

        // (AC-1.8)
        [Test]
        [Explicit("Measures wall clock. Run by hand, on one machine, before and after the change.")]
        public async Task MeasureFiftyFeatureForecastWallClock()
        {
            var timings = new List<long>();

            for (var run = 0; run < RunsPerMeasurement; run++)
            {
                timings.Add(await TimeOneForecast());
            }

            await TestContext.Out.WriteLineAsync(
                $"Fifty-Feature Portfolio forecast at {ForecastSimulationLimits.Default.Trials} runs: " +
                $"{string.Join(" ms, ", timings)} ms " +
                $"(fastest {timings.Min()} ms, median {timings.Order().ElementAt(timings.Count / 2)} ms)");

            Assert.That(timings, Is.Not.Empty);
        }

        private static async Task<long> TimeOneForecast()
        {
            var forecastThroughput = new Mock<IForecastThroughput>();
            var featureRepository = new Mock<IFeatureRepository>();

            var teams = Enumerable.Range(0, Teams).Select(index => ATeamThatDelivers(index, forecastThroughput)).ToArray();

            var features = Enumerable
                .Range(0, Features)
                .Select(index => new Feature(teams[index % Teams], RemainingItemsPerFeature)
                {
                    Id = index + 1,
                    ReferenceId = $"PROBE-{index + 1}",
                    Name = $"Probe Feature {index + 1}",
                    Order = $"{(index + 1) * 10}",
                })
                .ToList();

            featureRepository.Holds(features);

            var portfolio = new Portfolio { Id = 1, Name = "Probe Portfolio" };
            foreach (var held in features)
            {
                held.IsHeldBy(portfolio);
            }

            var forecastService = new ForecastService(LeafCapacityFromTheTeam.OfNoTeam,
                new RandomNumberService(),
                Mock.Of<ILogger<ForecastService>>(),
                Mock.Of<ITeamMetricsService>(),
                forecastThroughput.Object,
                featureRepository.Object,
                new Lighthouse.Backend.Tests.TestDoubles.ForecastsKeptOnTheFeatures(featureRepository.Object),
                Mock.Of<Lighthouse.Backend.Modules.Forecasting.Contracts.IForecastInputFingerprintStore>(),
                new NothingWaitsForAnything(),
                new ForecastSimulation(new DrawsAfreshEveryTime(), ForecastSimulationLimits.Default),
                TimeProvider.System,
                UnitsOfTheTeams.Of(teams));

            var stopwatch = Stopwatch.StartNew();
            await forecastService.UpdateForecastsForPortfolio(portfolio, DateOnly.MinValue);
            stopwatch.Stop();

            return stopwatch.ElapsedMilliseconds;
        }

        /// <summary>
        /// Histories that differ between Teams on purpose: a run lasts as long as its slowest Team, and
        /// Teams that all deliver alike would hide that.
        /// </summary>
        private static Team ATeamThatDelivers(int index, Mock<IForecastThroughput> forecastThroughput)
        {
            var team = new Team
            {
                Id = index + 1,
                Name = $"Probe Team {index + 1}",
                FeatureWIP = 1 + (index % 3),
            };

            var history = Enumerable.Range(0, 30).Select(day => (day + index) % (2 + (index % 4))).ToArray();
            var throughput = RunChartDataGenerator.GenerateThroughput(history);

            forecastThroughput
                .Setup(service => service.StatusOf(team, It.IsAny<Func<DateOnly, ForecastWindow>>(), It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(throughput, false, null));

            return team;
        }
    }
}
