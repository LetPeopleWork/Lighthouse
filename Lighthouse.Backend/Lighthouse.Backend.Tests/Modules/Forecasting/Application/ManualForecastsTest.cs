using Lighthouse.Backend.Modules.Licensing.Contracts;
using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Tests.API;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>It is half past midnight on Friday 16 January 2026 in Zurich, and still the 15th in UTC.</summary>
    [TestFixture]
    public class ManualForecastsTest
    {
        private const string NoDays = "";

        private static readonly DateOnly Today = new(2026, 1, 16);

        private static readonly Throughput FinishedItems = RunChartDataGenerator.GenerateThroughput([1, 0, 2]);

        // Working days until all items are done, and how often: 50 % by day 2, 70 % by day 4, 85 % by day 6, all by day 8.
        private static readonly Dictionary<int, int> DoneInTwoToEightDays = new() { [2] = 50, [4] = 20, [6] = 15, [8] = 15 };

        private static readonly Dictionary<int, int> NineToOneItems = new() { [9] = 50, [6] = 20, [4] = 15, [1] = 15 };

        private readonly Team leafUnit = new() { Id = 7, Name = "Payments" };

        private Mock<IForecastService> forecastService = null!;

        private Mock<IHowManySimulation> howManySimulation = null!;

        private Mock<IForecastThroughput> forecastThroughput = null!;

        private List<BlackoutPeriod> blackoutPeriods = [];

        private List<RecurringBlackoutRule> recurringRules = [];

        [SetUp]
        public void StartWithoutBlackoutDays()
        {
            forecastService = new Mock<IForecastService>();
            howManySimulation = new Mock<IHowManySimulation>();
            forecastThroughput = new Mock<IForecastThroughput>();
            blackoutPeriods = [];
            recurringRules = [];
        }

        public enum TwoDaysAway
        {
            NotAtAll,
            ByAPeriod,
            ByARule,
        }

        private static IEnumerable<TestCaseData> BlackoutDaysAndTheDatesTheyLeadTo()
        {
            yield return Row("no blackout day", [], [], "50: 2026-01-18, 70: 2026-01-20, 85: 2026-01-22, 95: 2026-01-24");
            yield return Row("two days on the way", [Away(19, 20)], [], "50: 2026-01-18, 70: 2026-01-22, 85: 2026-01-24, 95: 2026-01-26");
            yield return Row("the same two days by a rule", [], [MondayAndTuesdayOnce()], "50: 2026-01-18, 70: 2026-01-22, 85: 2026-01-24, 95: 2026-01-26");
            yield return Row("three days that start where a date would fall", [Away(18, 20)], [], "50: 2026-01-21, 70: 2026-01-23, 85: 2026-01-25, 95: 2026-01-27");

            static TestCaseData Row(string name, BlackoutPeriod[] periods, RecurringBlackoutRule[] rules, string dates) => new TestCaseData(periods, rules, dates).SetArgDisplayNames(name);
        }

        [TestCaseSource(nameof(BlackoutDaysAndTheDatesTheyLeadTo))]
        public async Task The_dates_count_working_days_from_the_day_of_the_instance(BlackoutPeriod[] periods, RecurringBlackoutRule[] rules, string expected)
        {
            blackoutPeriods.AddRange(periods);
            recurringRules.AddRange(rules);
            GivenTheItemsAreDoneIn(DoneInTwoToEightDays);

            var forecast = await Ask(remainingItems: 5);

            Assert.That(Dates(forecast), Is.EqualTo(expected));
        }

        [Test]
        public async Task A_rule_without_an_end_still_counts_for_the_date_furthest_away()
        {
            recurringRules.Add(EveryWeek(Today, null, DayOfWeek.Saturday, DayOfWeek.Sunday));
            GivenTheItemsAreDoneIn(new Dictionary<int, int> { [10] = 90, [100] = 10 });

            var forecast = await Ask(remainingItems: 5);

            Assert.That(Dates(forecast), Is.EqualTo("50: 2026-01-30, 70: 2026-01-30, 85: 2026-01-30, 95: 2026-06-05"));
        }

        [TestCase(TwoDaysAway.NotAtAll, 12)]
        [TestCase(TwoDaysAway.ByAPeriod, 10)]
        public async Task How_many_are_done_by_a_day_counts_the_working_days_until_then(TwoDaysAway twoDaysAway, int workingDays)
        {
            GivenTwoDaysAway(twoDaysAway);
            GivenItemsAreDoneWithin(workingDays, NineToOneItems);

            var forecast = await Ask(targetDay: Today.AddDays(12));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Counts(forecast), Is.EqualTo("50: 9, 70: 6, 85: 4, 95: 1"));
                Assert.That(Dates(forecast), Is.EqualTo(NoDays));
                Assert.That(forecast.Likelihood, Is.Null);
            }
        }

        [TestCase(TwoDaysAway.NotAtAll, 100)]
        [TestCase(TwoDaysAway.ByAPeriod, 40)]
        [TestCase(TwoDaysAway.ByARule, 40)]
        public async Task The_likelihood_counts_the_working_days_until_the_target(TwoDaysAway twoDaysAway, double likelihood)
        {
            GivenTwoDaysAway(twoDaysAway);
            GivenTheItemsAreDoneIn(new Dictionary<int, int> { [10] = 40, [12] = 60 });
            GivenItemsAreDoneWithin(twoDaysAway is TwoDaysAway.NotAtAll ? 12 : 10, NineToOneItems);

            var forecast = await Ask(remainingItems: 5, targetDay: Today.AddDays(12));

            Assert.That(forecast.Likelihood, Is.EqualTo(likelihood));
        }

        [Test]
        public async Task A_forecast_without_a_single_run_has_no_likelihood()
        {
            GivenTheItemsAreDoneIn([]);
            GivenItemsAreDoneWithin(12, NineToOneItems);

            var forecast = await Ask(remainingItems: 5, targetDay: Today.AddDays(12));

            Assert.That(forecast.Likelihood, Is.Null);
        }

        [TestCase(0)]
        [TestCase(-3)]
        public async Task A_target_that_is_today_or_over_gives_the_dates_alone(int daysFromToday)
        {
            GivenTheItemsAreDoneIn(DoneInTwoToEightDays);

            var forecast = await Ask(remainingItems: 5, targetDay: Today.AddDays(daysFromToday));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forecast.Dates, Has.Count.EqualTo(4));
                Assert.That(forecast.ItemCounts, Is.Empty);
                Assert.That(forecast.Likelihood, Is.Null);
            }
        }

        [TestCase(null)]
        [TestCase(0)]
        [TestCase(-1)]
        public async Task Without_items_and_a_day_there_is_nothing_to_forecast_and_no_complaint_about_the_data(int? remainingItems)
        {
            var forecast = await Ask(remainingItems);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((forecast.Dates.Count, forecast.ItemCounts.Count, forecast.Likelihood), Is.EqualTo((0, 0, (double?)null)));
                Assert.That((forecast.FilterApplied, forecast.ExcludedSummary, forecast.HasSufficientData), Is.EqualTo((false, (string?)null, true)));
            }
        }

        [TestCase(false, "Excluded 1 work items", false)]
        [TestCase(true, "Excluded 2 work items", true)]
        public async Task What_was_left_out_and_whether_the_data_is_enough_comes_from_the_item_counts_when_there_is_a_day(bool withTarget, string excluded, bool enoughData)
        {
            GivenTheItemsAreDoneIn(DoneInTwoToEightDays, "Excluded 1 work items");
            GivenItemsAreDoneWithin(12, NineToOneItems, "Excluded 2 work items");

            var forecast = await Ask(remainingItems: 5, targetDay: withTarget ? Today.AddDays(12) : null);

            Assert.That((forecast.FilterApplied, forecast.ExcludedSummary, forecast.HasSufficientData), Is.EqualTo((withTarget, excluded, enoughData)));
        }

        // The filter mode is part of each set-up, so a forecast that asks with another one gets no answer.
        private void GivenTheItemsAreDoneIn(Dictionary<int, int> workingDays, string? excluded = null)
        {
            var simulation = new SimulationResult();
            foreach (var (days, runs) in workingDays)
            {
                simulation.SimulationResults[days] = runs;
            }

            forecastService
                .Setup(service => service.When(leafUnit, 5, ThroughputFilterMode.SkipFilter))
                .ReturnsAsync(new WhenForecast(simulation, DateTime.UnixEpoch) { ExcludedSummary = excluded });
        }

        private void GivenItemsAreDoneWithin(int workingDays, Dictionary<int, int> itemCounts, string? excluded = null)
        {
            forecastThroughput
                .Setup(throughput => throughput.StatusOf(leafUnit, ThroughputFilterMode.SkipFilter))
                .Returns(new ForecastThroughputStatus(FinishedItems, true, excluded));
            howManySimulation
                .Setup(simulation => simulation.HowMany(FinishedItems, workingDays))
                .Returns(new HowManyForecast(itemCounts, workingDays, DateTime.UnixEpoch));
        }

        private void GivenTwoDaysAway(TwoDaysAway twoDaysAway)
        {
            if (twoDaysAway is TwoDaysAway.ByAPeriod)
            {
                blackoutPeriods.Add(Away(19, 20));
            }

            if (twoDaysAway is TwoDaysAway.ByARule)
            {
                recurringRules.Add(MondayAndTuesdayOnce());
            }
        }

        private static BlackoutPeriod Away(int firstDayOfJanuary, int lastDayOfJanuary)
            => new(new DateOnly(2026, 1, firstDayOfJanuary), new DateOnly(2026, 1, lastDayOfJanuary), "Away together");

        private static RecurringBlackoutRule MondayAndTuesdayOnce()
            => EveryWeek(new DateOnly(2026, 1, 19), new DateOnly(2026, 1, 20), DayOfWeek.Monday, DayOfWeek.Tuesday);

        private static RecurringBlackoutRule EveryWeek(DateOnly start, DateOnly? end, params DayOfWeek[] weekdays)
            => new(weekdays, 1, start, end, "Away together");

        private Task<ManualForecast> Ask(int? remainingItems = null, DateOnly? targetDay = null)
        {
            var periodStore = Mock.Of<IBlackoutPeriodStore>(store => store.GetAll() == blackoutPeriods);
            var ruleStore = Mock.Of<IRecurringBlackoutRuleStore>(store => store.GetAll() == recurringRules);
            var clock = new FakeLighthouseClock(new DateTimeOffset(2026, 1, 15, 23, 30, 0, TimeSpan.Zero), TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich"));
            var manualForecasts = new ManualForecasts(
                forecastService.Object,
                howManySimulation.Object,
                forecastThroughput.Object,
                new BlackoutPeriodService(periodStore, ruleStore, Mock.Of<IDomainEventDispatcher>(), new SetUpLicence(Mock.Of<ILicenseService>())),
                clock);

            return manualForecasts.Of(leafUnit, remainingItems, targetDay, ThroughputFilterMode.SkipFilter);
        }

        private static string Dates(ManualForecast forecast)
            => string.Join(", ", forecast.Dates.Select(date => $"{date.Percentile}: {date.ExpectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}"));

        private static string Counts(ManualForecast forecast)
            => string.Join(", ", forecast.ItemCounts.Select(itemCount => $"{itemCount.Percentile}: {itemCount.Count}"));
    }
}
