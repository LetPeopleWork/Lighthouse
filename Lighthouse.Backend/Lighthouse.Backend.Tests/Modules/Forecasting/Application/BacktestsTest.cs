using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.API;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    [TestFixture]
    public class BacktestsTest
    {
        private static readonly DateOnly Today = new(2026, 3, 1);

        private static readonly DateOnly Start = Today.AddDays(-60);

        private static readonly DateOnly End = Today.AddDays(-30);

        private static readonly DateOnly HistoryStart = Today.AddDays(-90);

        private static readonly DateOnly HistoryEnd = Start;

        [TestCase(ThroughputFilterMode.RespectTeamSetting)]
        [TestCase(ThroughputFilterMode.ApplyFilter)]
        [TestCase(ThroughputFilterMode.SkipFilter)]
        public void The_history_is_forecast_over_the_working_days_of_the_period_and_set_beside_what_was_finished(ThroughputFilterMode mode)
        {
            var leafUnit = new Team { Id = 12, Name = "Payments" };
            var history = RunChartDataGenerator.GenerateThroughput([2, 1, 3]);
            var finished = RunChartDataGenerator.GenerateThroughput([2, 3, 2]);
            var blackoutDay = Start.AddDays(5);
            var spread = new Dictionary<int, int> { [1] = 5, [4] = 10, [6] = 15, [8] = 20, [9] = 50 };
            var forecast = new HowManyForecast(spread, 29, DateTime.UnixEpoch);
            var throughput = Mock.Of<IUnitThroughput>(reads =>
                reads.WithoutBlackoutDays(leafUnit, AsDateTime(HistoryStart), AsDateTime(HistoryEnd), mode) == history
                && reads.Of(leafUnit, AsDateTime(Start), AsDateTime(End), mode) == finished);
            var blackoutPeriods = Mock.Of<IBlackoutPeriodService>(blackouts =>
                blackouts.GetEffectiveBlackoutDays(AsDateTime(Start), AsDateTime(End)) == new[] { new BlackoutPeriod(blackoutDay, blackoutDay, string.Empty) });
            var simulation = Mock.Of<IHowManySimulation>(howMany =>
                howMany.HowMany(history, 29) == forecast);
            var notice = Mock.Of<IForecastThroughput>(notices =>
                notices.StatusOf(leafUnit, mode) == new ForecastThroughputStatus(history, true, "Excluded 2 bugs"));
            Assert.That(
                BacktestPeriods.TryCreate(Today, Start, End, HistoryStart, HistoryEnd, out var periods, out _), Is.True);

            var backtest = new Backtests(throughput, simulation, blackoutPeriods, notice).Of(leafUnit, periods!, mode);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(backtest.Periods, Is.EqualTo(periods));
                Assert.That(
                    string.Join(", ", backtest.Percentiles.Select(itemCount => $"{itemCount.Percentile}: {itemCount.Count}")),
                    Is.EqualTo("50: 9, 70: 8, 85: 6, 95: 4"));
                Assert.That(backtest.ActualThroughput, Is.EqualTo(7));
                Assert.That((backtest.FilterApplied, backtest.ExcludedSummary), Is.EqualTo((true, "Excluded 2 bugs")));
            }
        }

        private static DateTime AsDateTime(DateOnly day) => day.ToDateTime(TimeOnly.MinValue);
    }
}
