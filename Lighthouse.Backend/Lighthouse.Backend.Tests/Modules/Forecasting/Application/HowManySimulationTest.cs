using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Tests.API;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    [TestFixture]
    public class HowManySimulationTest
    {
        // The real-data row reads a window two or three days wide, which a draw without a fixed start misses now and then.
        private const int TheSeedOfTheRealDataForecast = 20260916;

        private Mock<ILeafUnitCreatedItems> createdItemsMock = null!;

        [SetUp]
        public void Setup()
        {
            createdItemsMock = new Mock<ILeafUnitCreatedItems>();
        }

        [Test]
        public void HowMany_ReturnsHowManyForecast()
        {
            var subject = CreateHowManyWithPersistentThroughput();

            var forecast = subject.HowMany(new Throughput([]), TimeSpan.FromHours(0).Days);

            Assert.That(forecast, Is.InstanceOf<HowManyForecast>());
        }

        [Test]
        [TestCase(7)]
        [TestCase(14)]
        [TestCase(30)]
        [TestCase(90)]
        public void HowMany_ThroughputOfOne_AllPercentilesEqualTimespan(int timespan)
        {
            var subject = CreateHowManyWithPersistentThroughput();

            var forecast = subject.HowMany(RunChartDataGenerator.GenerateThroughput([1]), TimeSpan.FromDays(timespan).Days);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forecast.GetProbability(50), Is.EqualTo(timespan));
                Assert.That(forecast.GetProbability(70), Is.EqualTo(timespan));
                Assert.That(forecast.GetProbability(85), Is.EqualTo(timespan));
                Assert.That(forecast.GetProbability(95), Is.EqualTo(timespan));
            }
        }

        [Test]
        [TestCase(7, 2026, 3, 21)]
        [TestCase(30, 2026, 4, 13)]
        public void HowMany_IsStampedWithTheClockInstant_AndItsTargetDateCountsFromThere(int days, int targetYear, int targetMonth, int targetDay)
        {
            var subject = CreateHowManyWithPersistentThroughput(new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, 23, 30, 0, TimeSpan.Zero)));

            var forecast = subject.HowMany(RunChartDataGenerator.GenerateThroughput([1]), days);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forecast.CreationTime, Is.EqualTo(new DateTime(2026, 3, 14, 23, 30, 0, DateTimeKind.Utc)));
                Assert.That(forecast.TargetDate, Is.EqualTo(new DateTime(targetYear, targetMonth, targetDay, 23, 30, 0, DateTimeKind.Utc)));
            }
        }

        [Test]
        public void HowMany_FixedThroughputAndSimulatedDays_ReturnsCorrectForecast()
        {
            var subject = CreateHowManyWithRealThroughput();
            var throughput = RunChartDataGenerator.GenerateThroughput([2, 0, 0, 5, 1, 3, 2, 4, 0, 0, 1, 1, 2, 4, 0, 0, 0, 1, 0, 1, 2, 0, 0, 0, 0, 0, 0, 1, 2, 0, 0]);

            var forecast = subject.HowMany(throughput, 10);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forecast.GetProbability(50), Is.InRange(9, 11));
                Assert.That(forecast.GetProbability(70), Is.InRange(7, 9));
                Assert.That(forecast.GetProbability(85), Is.InRange(5, 7));
                Assert.That(forecast.GetProbability(95), Is.InRange(3, 5));
            }
        }

        [Test]
        public void PredictWorkItemCreation_GivenWorkItemTypes_CreatesHowManyForecast()
        {
            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-30);
            var endDate = TestToday.AmbientAsUtcMidnight;

            const int daysToForecast = 10;
            var workItemTypes = new[] { "User Story" };

            var itemCreationRunChart = new RunChartData(RunChartDataGenerator.GenerateRunChartData([2, 0, 0, 5, 1, 3, 2, 4, 0, 0, 1, 1, 2, 4, 0, 0, 0, 1, 0, 1, 2, 0, 0, 0, 0, 0, 0, 1, 2, 0, 0]));
            var team = new Team { Name = "Team" };

            createdItemsMock.Setup(x => x.Of(team, workItemTypes, startDate, endDate)).Returns(itemCreationRunChart);

            var subject = CreateHowManyWithRealThroughput();
            var itemCreationForecast = subject.PredictWorkItemCreation(team, workItemTypes, startDate, endDate, daysToForecast);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(itemCreationForecast.GetProbability(50), Is.InRange(9, 11));
                Assert.That(itemCreationForecast.GetProbability(70), Is.InRange(7, 9));
                Assert.That(itemCreationForecast.GetProbability(85), Is.InRange(5, 7));
                Assert.That(itemCreationForecast.GetProbability(95), Is.InRange(3, 5));
            }
        }

        [Test]
        public void HowMany_RealData_RunRealForecast_ExpectCorrectResults()
        {
            var subject = CreateHowManyWithPinnedDraws();
            var throughput = RunChartDataGenerator.GenerateThroughput([2, 0, 0, 5, 1, 3, 2, 4, 0, 0, 1, 1, 2, 4, 0, 0, 0, 1, 0, 1, 2, 0, 0, 0, 0, 0, 0, 1, 2, 0, 0]);

            var forecast = subject.HowMany(throughput, 30);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forecast.GetProbability(50), Is.InRange(30, 33));
                Assert.That(forecast.GetProbability(70), Is.InRange(27, 29));
                Assert.That(forecast.GetProbability(85), Is.InRange(23, 25));
                Assert.That(forecast.GetProbability(95), Is.InRange(19, 21));
            }
        }

        [Test]
        public void HowMany_SimulatesExactlyTheConfiguredNumberOfRuns()
        {
            var subject = CreateHowManyWithPersistentThroughput();

            var forecast = subject.HowMany(RunChartDataGenerator.GenerateThroughput([1]), 7);

            Assert.That(forecast.TotalTrials, Is.EqualTo(ForecastSimulationLimits.Default.Trials));
        }

        private static HowManySimulation CreateHowManyWithPersistentThroughput() => CreateHowManyWithPersistentThroughput(TimeProvider.System);

        private static HowManySimulation CreateHowManyWithPersistentThroughput(TimeProvider timeProvider)
            => ForecastServiceParts.AHowManySimulation(Mock.Of<ILeafUnitCreatedItems>(), new ForecastSimulation(new DrawsTheSameNumberEveryTime(), ForecastSimulationLimits.Default), timeProvider);

        private HowManySimulation CreateHowManyWithRealThroughput()
            => ForecastServiceParts.AHowManySimulation(createdItemsMock.Object, new ForecastSimulation(new DrawsAfreshEveryTime(), ForecastSimulationLimits.Default), TimeProvider.System);

        private static HowManySimulation CreateHowManyWithPinnedDraws()
            => ForecastServiceParts.AHowManySimulation(Mock.Of<ILeafUnitCreatedItems>(), new ForecastSimulation(new DrawsFromAPinnedStartingNumber(TheSeedOfTheRealDataForecast), ForecastSimulationLimits.Default), TimeProvider.System);
    }
}
