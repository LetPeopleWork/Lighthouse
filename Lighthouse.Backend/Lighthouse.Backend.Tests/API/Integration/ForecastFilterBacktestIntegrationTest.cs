using Lighthouse.Backend.Modules.FlowMetrics.Application;
using System.Text.Json;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using System.Runtime.CompilerServices;

namespace Lighthouse.Backend.Tests.API.Integration
{
    [TestFixture]
    public class ForecastFilterBacktestIntegrationTest
    {
        private const int TeamId = 9101;

        private Mock<IHowManySimulation> howManySimulationMock;
        private Mock<IUnitThroughput> unitThroughputMock;
        private Mock<IForecastThroughput> forecastThroughputMock;
        private Mock<IUnitReader> unitReaderMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private Mock<IForecastUpdater> forecastUpdaterMock;
        private Team team;
        private ForecastController subject;

        [SetUp]
        public void Setup()
        {
            howManySimulationMock = new Mock<IHowManySimulation>();
            unitThroughputMock = new Mock<IUnitThroughput>();
            forecastThroughputMock = new Mock<IForecastThroughput>();
            unitReaderMock = new Mock<IUnitReader>();
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns([]);
            forecastUpdaterMock = new Mock<IForecastUpdater>();

            team = new Team { Id = TeamId, Name = "Premium-Backtest-Team" };
            unitReaderMock.Setup(r => r.FindTeam(TeamId)).Returns(team);

            howManySimulationMock
                .Setup(s => s.HowMany(It.IsAny<Throughput>(), It.IsAny<int>()))
                .Returns(new HowManyForecast(new Dictionary<int, int> { { 10, 1 } }, 14, TestToday.FrozenNow.UtcDateTime));

            unitThroughputMock
                .Setup(s => s.Of(It.IsAny<Team>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(new Throughput([]));

            unitThroughputMock
                .Setup(s => s.Of(It.IsAny<Team>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<ThroughputFilterMode>()))
                .Returns(new Throughput([]));

            subject = new ForecastController(
                forecastUpdaterMock.Object,
                new ManualForecasts(Mock.Of<IForecastService>(), howManySimulationMock.Object, forecastThroughputMock.Object, blackoutPeriodServiceMock.Object, TestToday.Clock),
                new NewItemForecasts(howManySimulationMock.Object, TestToday.Clock),
                howManySimulationMock.Object,
                unitReaderMock.Object,
                Mock.Of<IFeatureWorkReader>(),
                unitThroughputMock.Object,
                blackoutPeriodServiceMock.Object,
                TestToday.Clock,
                Mock.Of<Lighthouse.Backend.Modules.Forecasting.Contracts.IForecastInputFingerprintStore>(),
                forecastThroughputMock.Object);
        }

        [Test]
        public void Backtest_PremiumTenantTeamWithFilterApplyOverrideFalse_RunsAgainstUnfilteredHistoricalThroughput()
        {
            StubBlackoutAwareThroughput(ThroughputFilterMode.SkipFilter);
            StubForecastStatus(ThroughputFilterMode.SkipFilter, filterApplied: false, excludedSummary: null);

            RunBacktest(applyFilterOverride: false);

            unitThroughputMock.Verify(
                s => s.WithoutBlackoutDays(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), ThroughputFilterMode.SkipFilter),
                Times.Once);
        }

        [Test]
        public void Backtest_PremiumTenantTeamWithFilterApplyOverrideTrue_RunsAgainstFilteredHistoricalThroughput()
        {
            StubBlackoutAwareThroughput(ThroughputFilterMode.ApplyFilter);
            StubForecastStatus(ThroughputFilterMode.ApplyFilter, filterApplied: true, excludedSummary: "Excluded 3 work items via team forecast filter");

            RunBacktest(applyFilterOverride: true);

            unitThroughputMock.Verify(
                s => s.WithoutBlackoutDays(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), ThroughputFilterMode.ApplyFilter),
                Times.Once);
        }

        [Test]
        public void Backtest_PremiumTenantTeamWithFilterApplyOverrideOmitted_DefaultsToFilteredViaTeamSetting()
        {
            StubBlackoutAwareThroughput(ThroughputFilterMode.RespectTeamSetting);
            StubForecastStatus(ThroughputFilterMode.RespectTeamSetting, filterApplied: true, excludedSummary: "Excluded 2 work items via team forecast filter");

            RunBacktest(applyFilterOverride: null);

            unitThroughputMock.Verify(
                s => s.WithoutBlackoutDays(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), ThroughputFilterMode.RespectTeamSetting),
                Times.Once);
        }

        [TestCase(true, ThroughputFilterMode.ApplyFilter)]
        [TestCase(false, ThroughputFilterMode.SkipFilter)]
        public void Backtest_ActualThroughput_IsCountedWithTheSameFilterChoice(bool applyFilterOverride, ThroughputFilterMode mode)
        {
            StubBlackoutAwareThroughput(mode);
            StubForecastStatus(mode, filterApplied: applyFilterOverride, excludedSummary: null);
            unitThroughputMock
                .Setup(s => s.Of(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), mode))
                .Returns(RunChartDataGenerator.GenerateThroughput([2, 0, 1]));

            var result = RunBacktest(applyFilterOverride);

            Assert.That(result.ActualThroughput, Is.EqualTo(3));
        }

        [Test]
        public void Backtest_TheFilterChoiceAndTheActualThroughputKeepTheirPublishedNames()
        {
            var input = JsonSerializer.Deserialize<BacktestInputDto>("""{"startDate":"2026-05-01","endDate":"2026-05-30","historicalStartDate":"2026-04-01","historicalEndDate":"2026-04-30","applyFilterOverride":false}""", JsonSerializerOptions.Web)!;
            var answer = JsonSerializer.SerializeToElement(new BacktestResultDto(default, default, default, default) { ActualThroughput = 3 }, JsonSerializerOptions.Web);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(input.ApplyFilterOverride, Is.False);
                Assert.That(answer.GetProperty("actualThroughput").GetInt32(), Is.EqualTo(3));
            }
        }

        [Test]
        public void Backtest_ResultDto_IncludesFilterAppliedAndExcludedSummaryForChip()
        {
            const string summary = "Excluded 5 work items via team forecast filter";
            StubBlackoutAwareThroughput(ThroughputFilterMode.ApplyFilter);
            StubForecastStatus(ThroughputFilterMode.ApplyFilter, filterApplied: true, excludedSummary: summary);

            var result = RunBacktest(applyFilterOverride: true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FilterApplied, Is.True);
                Assert.That(result.ExcludedSummary, Is.EqualTo(summary));
            }
        }

        [Test]
        public void Backtest_PremiumTenantTeamWithoutFilter_IgnoresOverrideAndReturnsUnfilteredResult()
        {
            StubBlackoutAwareThroughput(ThroughputFilterMode.ApplyFilter);
            StubForecastStatus(ThroughputFilterMode.ApplyFilter, filterApplied: false, excludedSummary: null);

            var result = RunBacktest(applyFilterOverride: true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FilterApplied, Is.False);
                Assert.That(result.ExcludedSummary, Is.Null);
            }
        }

        [Test]
        public void Backtest_WindowContainsBlackoutDays_ForecastHorizonExcludesThem()
        {
            var today = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight);
            var windowStart = today.AddDays(-58);
            var windowEnd = windowStart.AddDays(28);
            var blackoutStart = windowStart.AddDays(10);
            blackoutPeriodServiceMock
                .Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(BlackoutPeriods((blackoutStart, blackoutStart.AddDays(2))));
            var capturedHorizon = CaptureForecastHorizon();
            StubBlackoutAwareThroughput(ThroughputFilterMode.RespectTeamSetting);
            StubForecastStatus(ThroughputFilterMode.RespectTeamSetting, filterApplied: false, excludedSummary: null);

            RunBacktest(applyFilterOverride: null, windowStart, windowEnd);

            Assert.That(capturedHorizon.Value, Is.EqualTo(25));
        }

        [Test]
        public void Backtest_WindowWithoutBlackoutDays_ForecastHorizonIsCalendarSpan()
        {
            var today = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight);
            var windowStart = today.AddDays(-58);
            var windowEnd = windowStart.AddDays(28);
            var capturedHorizon = CaptureForecastHorizon();
            StubBlackoutAwareThroughput(ThroughputFilterMode.RespectTeamSetting);
            StubForecastStatus(ThroughputFilterMode.RespectTeamSetting, filterApplied: false, excludedSummary: null);

            RunBacktest(applyFilterOverride: null, windowStart, windowEnd);

            Assert.That(capturedHorizon.Value, Is.EqualTo(28));
        }

        private StrongBox<int> CaptureForecastHorizon()
        {
            var capturedHorizon = new StrongBox<int>(-1);
            howManySimulationMock
                .Setup(s => s.HowMany(It.IsAny<Throughput>(), It.IsAny<int>()))
                .Callback<Throughput, int>((_, days) => capturedHorizon.Value = days)
                .Returns(new HowManyForecast(new Dictionary<int, int> { { 10, 1 } }, 14, TestToday.FrozenNow.UtcDateTime));
            return capturedHorizon;
        }

        private static List<BlackoutPeriod> BlackoutPeriods(params (DateOnly Start, DateOnly End)[] periods)
        {
            return periods
                .Select(p => new BlackoutPeriod(p.Start, p.End, string.Empty))
                .ToList();
        }

        private void StubBlackoutAwareThroughput(ThroughputFilterMode mode)
        {
            unitThroughputMock
                .Setup(s => s.WithoutBlackoutDays(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), mode))
                .Returns(new Throughput([]));
        }

        private void StubForecastStatus(ThroughputFilterMode mode, bool filterApplied, string? excludedSummary)
        {
            var runChart = new Throughput([]);
            var status = new ForecastThroughputStatus(runChart, filterApplied, excludedSummary);
            forecastThroughputMock.Setup(s => s.StatusOf(team, mode)).Returns(status);
        }

        private BacktestResultDto RunBacktest(bool? applyFilterOverride)
        {
            var today = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight);
            return RunBacktest(applyFilterOverride, today.AddDays(-60), today.AddDays(-30));
        }

        private BacktestResultDto RunBacktest(bool? applyFilterOverride, DateOnly windowStart, DateOnly windowEnd)
        {
            var input = new BacktestInputDto
            {
                StartDate = windowStart,
                EndDate = windowEnd,
                HistoricalStartDate = windowStart.AddDays(-60),
                HistoricalEndDate = windowStart,
                ApplyFilterOverride = applyFilterOverride,
            };

            var response = subject.RunBacktest(TeamId, input);

            Assert.That(response.Result, Is.InstanceOf<OkObjectResult>(), "Controller did not return Ok");
            var okResult = (OkObjectResult)response.Result!;
            return (BacktestResultDto)okResult.Value!;
        }
    }
}
