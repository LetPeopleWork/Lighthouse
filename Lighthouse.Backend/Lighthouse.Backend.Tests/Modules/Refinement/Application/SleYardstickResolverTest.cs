using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.Modules.Refinement.Application
{
    [TestFixture]
    public class SleYardstickResolverTest
    {
        private static readonly DateTimeOffset Now = new(2026, 10, 2, 23, 30, 0, TimeSpan.Zero);

        private static readonly TimeZoneInfo ZoneAlreadyOnTheNextDay = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

        private static readonly DateTime Today = new(2026, 10, 3, 0, 0, 0, DateTimeKind.Utc);

        [TestCase(85, 7)]
        [TestCase(1, 1)]
        [TestCase(50, 30)]
        [TestCase(99, 365)]
        public void ALeafUnitWithAWholeServiceLevelExpectationAnswersItsOwnNumbersWithoutAskingForAnyMetric(int probability, int days)
        {
            var leafUnit = new Team { ServiceLevelExpectationProbability = probability, ServiceLevelExpectationRange = days };
            var unitMetricsThatRefuseEveryQuestion = new Mock<IUnitMetrics>(MockBehavior.Strict);

            var yardstick = YardstickFor(leafUnit, unitMetricsThatRefuseEveryQuestion.Object);

            Assert.That(yardstick, Is.EqualTo(new Yardstick(YardstickSource.Sle, days, probability)));
        }

        [TestCase(0, 0)]
        [TestCase(85, 0)]
        [TestCase(0, 7)]
        public void ALeafUnitWithoutAWholeServiceLevelExpectationTakesThe85thPercentileOfItsDefaultCycleTimeOverItsRollingThroughputWindow(int probability, int days)
        {
            var leafUnit = new Team { ServiceLevelExpectationProbability = probability, ServiceLevelExpectationRange = days, ThroughputHistory = 45 };
            var fortyFiveDaysUpToAndIncludingToday = new DateTime(2026, 8, 20, 0, 0, 0, DateTimeKind.Utc);
            var unitMetrics = UnitMetricsAnswering(leafUnit, fortyFiveDaysUpToAndIncludingToday, Today, new(50, 5), new(70, 8), new(85, 12), new(95, 20));

            var yardstick = YardstickFor(leafUnit, unitMetrics);

            Assert.That(yardstick, Is.EqualTo(new Yardstick(YardstickSource.CycleTimeFallback, 12, 85)));
        }

        [Test]
        public void ALeafUnitWithAFixedThroughputWindowTakesThePercentileOverThoseDates()
        {
            var start = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = new DateTime(2026, 4, 15, 0, 0, 0, DateTimeKind.Utc);
            var leafUnit = new Team { UseFixedDatesForThroughput = true, ThroughputHistoryStartDate = start, ThroughputHistoryEndDate = end };
            var unitMetrics = UnitMetricsAnswering(leafUnit, start, end, new PercentileValue(85, 12));

            var yardstick = YardstickFor(leafUnit, unitMetrics);

            Assert.That(yardstick, Is.EqualTo(new Yardstick(YardstickSource.CycleTimeFallback, 12, 85)));
        }

        [Test]
        public void ALeafUnitThatFinishedNothingInItsWindowHasNoYardstick()
        {
            var leafUnit = new Team();
            var unitMetrics = UnitMetricsAnswering(leafUnit, DefaultWindowStart(), Today);

            var yardstick = YardstickFor(leafUnit, unitMetrics);

            Assert.That(yardstick, Is.EqualTo(new Yardstick(YardstickSource.Unavailable, null, null)));
        }

        [Test]
        public void PercentilesWithoutAn85thEntryLeaveNoYardstick()
        {
            var leafUnit = new Team();
            var unitMetrics = UnitMetricsAnswering(leafUnit, DefaultWindowStart(), Today, new(50, 5), new(70, 8), new(95, 20));

            var yardstick = YardstickFor(leafUnit, unitMetrics);

            Assert.That(yardstick, Is.EqualTo(new Yardstick(YardstickSource.Unavailable, null, null)));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void AnEmpty85thPercentileLeavesNoYardstick(int cycleTime)
        {
            var leafUnit = new Team();
            var unitMetrics = UnitMetricsAnswering(leafUnit, DefaultWindowStart(), Today, new(50, cycleTime), new(70, cycleTime), new(85, cycleTime), new(95, cycleTime));

            var yardstick = YardstickFor(leafUnit, unitMetrics);

            Assert.That(yardstick, Is.EqualTo(new Yardstick(YardstickSource.Unavailable, null, null)));
        }

        [Test]
        public void TheSmallestRealCycleTimeIsStillAYardstick()
        {
            var leafUnit = new Team();
            var unitMetrics = UnitMetricsAnswering(leafUnit, DefaultWindowStart(), Today, new PercentileValue(85, 1));

            var yardstick = YardstickFor(leafUnit, unitMetrics);

            Assert.That(yardstick, Is.EqualTo(new Yardstick(YardstickSource.CycleTimeFallback, 1, 85)));
        }

        private static DateTime DefaultWindowStart() => Today.AddDays(1 - Team.DefaultThroughputHistoryDays);

        /// <summary>
        /// Gives the asked-for percentiles only for this unit and window. Every other unit or window, and every named
        /// Cycle Time, answers a number no test expects.
        /// </summary>
        private static IUnitMetrics UnitMetricsAnswering(Unit unit, DateTime startDate, DateTime endDate, params PercentileValue[] percentiles)
        {
            var unitMetrics = new Mock<IUnitMetrics>();
            unitMetrics
                .Setup(metrics => metrics.CycleTimePercentiles(It.IsAny<Unit>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns([new PercentileValue(85, 77)]);
            unitMetrics
                .Setup(metrics => metrics.NamedCycleTimePercentiles(It.IsAny<Unit>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int>()))
                .Returns([new PercentileValue(85, 99)]);
            unitMetrics
                .Setup(metrics => metrics.CycleTimePercentiles(unit, startDate, endDate))
                .Returns(percentiles);

            return unitMetrics.Object;
        }

        private static Yardstick YardstickFor(Team leafUnit, IUnitMetrics unitMetrics)
        {
            var resolver = ActivatorUtilities.CreateInstance<SleYardstickResolver>(new EverythingElseAnswersNothing(
                unitMetrics,
                new LeafCapacityFromTheTeam(_ => Task.FromResult<Team?>(leafUnit)),
                new FakeLighthouseClock(Now, ZoneAlreadyOnTheNextDay)));

            return resolver.For(leafUnit);
        }

        private sealed class EverythingElseAnswersNothing(params object[] given) : IServiceProvider
        {
            public object? GetService(Type serviceType)
                => Array.Find(given, serviceType.IsInstanceOfType)
                    ?? ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(serviceType))!).Object;
        }
    }
}
