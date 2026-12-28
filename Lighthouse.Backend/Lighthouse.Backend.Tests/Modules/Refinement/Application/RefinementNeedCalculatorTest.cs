using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Services.Interfaces;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Refinement.Application
{
    [TestFixture]
    public class RefinementNeedCalculatorTest
    {
        private static readonly DateOnly NextThursday = new(2026, 10, 8);

        private static readonly DateOnly ThursdayAfter = new(2026, 10, 15);

        private static readonly DateTime NextThursdayAtMidnight = new(2026, 10, 8, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime ThursdayAfterAtMidnight = new(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc);


        private static readonly RefinementCalendarFacts RefiningOnThursday = new(NextThursday, false, 6)
        {
            Cycle = new RefinementCycle(NextThursday, ThursdayAfter),
        };

        // Five of a hundred runs pull 10, ten pull 8, twenty pull 6, fifteen pull 5 and the rest 3.
        private static readonly Dictionary<int, int> FiveToEight = new() { [10] = 5, [8] = 10, [6] = 20, [5] = 15, [3] = 50 };

        private Mock<IRefinementCalendar> calendarMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private Mock<IForecastThroughput> forecastThroughputMock;
        private Mock<IHowManySimulation> howManySimulationMock;
        private Throughput throughput;
        private List<BlackoutPeriod> blackoutDays;
        private RefinementNeedCalculator subject;

        private Lighthouse.Backend.Tests.TestDoubles.RefinementSettingsHeldInMemory refinementSettings = new();

        [SetUp]
        public void SetUp()
        {
            refinementSettings = new();
            calendarMock = new Mock<IRefinementCalendar>();
            calendarMock.Setup(calendar => calendar.FactsFor(It.IsAny<RefinementCadence?>())).Returns(RefiningOnThursday);

            blackoutDays = [];
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            blackoutPeriodServiceMock
                .Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(() => blackoutDays);

            throughput = new Throughput([]);
            forecastThroughputMock = new Mock<IForecastThroughput>();
            TheThroughputHistoryIsSufficient(true);

            howManySimulationMock = new Mock<IHowManySimulation>();
            howManySimulationMock
                .Setup(service => service.HowMany(It.IsAny<Throughput>(), It.IsAny<int>()))
                .Returns((Throughput _, int days) => new HowManyForecast(FiveToEight, days, DateTime.UtcNow));

            subject = new RefinementNeedCalculator(
                calendarMock.Object,
                blackoutPeriodServiceMock.Object,
                forecastThroughputMock.Object,
                howManySimulationMock.Object,
                refinementSettings);
        }

        // The cycle runs from Thursday 8 to Thursday 15 October: seven working days after the 8th, the 15th included.
        [Test]
        public void The_range_is_the_How_Many_for_the_working_days_of_the_cycle_read_at_the_default_band()
        {
            var outlook = subject.For(ATeam(), 2);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outlook.Need.Verdict, Is.EqualTo(RefinementVerdict.Below));
                Assert.That(RangeOf(outlook), Is.EqualTo(((int?)5, (int?)8, (int?)50, (int?)85, (int?)7)));
                Assert.That(outlook.Calendar, Is.EqualTo(RefiningOnThursday));
            }

            howManySimulationMock.Verify(service => service.HowMany(throughput, 7), Times.Once);
            blackoutPeriodServiceMock.Verify(service => service.GetEffectiveBlackoutDays(NextThursdayAtMidnight, ThursdayAfterAtMidnight));
            forecastThroughputMock.Verify(service => service.StatusOf(It.IsAny<Team>(), ThroughputFilterMode.RespectTeamSetting));
        }

        [Test]
        public void A_blackout_day_inside_the_cycle_is_not_a_working_day()
        {
            blackoutDays = [new BlackoutPeriod(new DateOnly(2026, 10, 13), new DateOnly(2026, 10, 14), string.Empty)];

            var outlook = subject.For(ATeam(), 2);

            Assert.That(outlook.Need.Range?.HorizonWorkingDays, Is.EqualTo(5));
            howManySimulationMock.Verify(service => service.HowMany(throughput, 5), Times.Once);
        }

        [Test]
        public void A_blackout_day_before_the_next_Refinement_no_longer_changes_the_number()
        {
            blackoutDays = [new BlackoutPeriod(new DateOnly(2026, 10, 5), new DateOnly(2026, 10, 5), string.Empty)];

            var outlook = subject.For(ATeam(), 2);

            Assert.That(outlook.Need.Range?.HorizonWorkingDays, Is.EqualTo(7));
        }

        [Test]
        public void The_Teams_band_chooses_the_likelihoods_the_range_is_read_at()
        {
            var team = ATeam();
            KeptFor(team).Band = new RefinementBand { LowPercentile = 30, HighPercentile = 95 };

            var outlook = subject.For(team, 11);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outlook.Need.Verdict, Is.EqualTo(RefinementVerdict.Above));
                Assert.That(RangeOf(outlook), Is.EqualTo(((int?)3, (int?)10, (int?)30, (int?)95, (int?)7)));
            }
        }

        // A next Refinement with none after it for a year is no Refinement worth planning for, as with no cadence.
        [Test]
        public void A_next_Refinement_without_a_cycle_gives_no_range_because_there_is_no_cadence()
        {
            calendarMock.Setup(calendar => calendar.FactsFor(It.IsAny<RefinementCadence?>())).Returns(new RefinementCalendarFacts(NextThursday, false, 6));

            var outlook = subject.For(ATeam(), 2);

            Assert.That(outlook.Need, Is.EqualTo(RefinementNeed.Unavailable(NeedUnavailableReason.NoCadence)));
            howManySimulationMock.Verify(service => service.HowMany(It.IsAny<Throughput>(), It.IsAny<int>()), Times.Never);
        }

        [TestCase(4, RefinementVerdict.Below)]
        [TestCase(5, RefinementVerdict.In)]
        [TestCase(8, RefinementVerdict.In)]
        [TestCase(9, RefinementVerdict.Above)]
        public void The_ready_count_given_is_judged_against_the_range(int readyCount, RefinementVerdict expected)
        {
            Assert.That(subject.For(ATeam(), readyCount).Need.Verdict, Is.EqualTo(expected));
        }

        [Test]
        public void Without_a_next_Refinement_there_is_no_range_and_no_forecast_is_run()
        {
            calendarMock.Setup(calendar => calendar.FactsFor(It.IsAny<RefinementCadence?>())).Returns(RefinementCalendarFacts.None);

            var outlook = subject.For(ATeam(), 2);

            Assert.That(outlook.Need, Is.EqualTo(RefinementNeed.Unavailable(NeedUnavailableReason.NoCadence)));
            howManySimulationMock.Verify(service => service.HowMany(It.IsAny<Throughput>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public void Too_little_Throughput_history_gives_no_range_and_no_forecast_is_run()
        {
            TheThroughputHistoryIsSufficient(false);

            var outlook = subject.For(ATeam(), 2);

            Assert.That(outlook.Need, Is.EqualTo(RefinementNeed.Unavailable(NeedUnavailableReason.InsufficientData)));
            howManySimulationMock.Verify(service => service.HowMany(It.IsAny<Throughput>(), It.IsAny<int>()), Times.Never);
        }

        [TestCase(false, false, false, NeedUnavailableReason.NoRefinementStates)]
        [TestCase(false, false, true, NeedUnavailableReason.NoRefinementStates)]
        [TestCase(false, true, false, NeedUnavailableReason.NoRefinementStates)]
        [TestCase(false, true, true, NeedUnavailableReason.NoRefinementStates)]
        [TestCase(true, false, false, NeedUnavailableReason.NoCadence)]
        [TestCase(true, false, true, NeedUnavailableReason.NoCadence)]
        [TestCase(true, true, false, NeedUnavailableReason.InsufficientData)]
        [TestCase(true, true, true, null)]
        public void The_most_basic_missing_piece_names_why_there_is_no_range(
            bool hasRefinementStates, bool hasCadence, bool hasSufficientData, NeedUnavailableReason? expected)
        {
            var reason = RefinementNeedCalculator.UnavailableReasonFor(hasRefinementStates, hasCadence, () => hasSufficientData);

            Assert.That(reason, Is.EqualTo(expected));
        }

        [Test]
        public void The_Throughput_history_is_not_read_while_set_up_is_missing()
        {
            var asked = false;

            RefinementNeedCalculator.UnavailableReasonFor(true, false, () => asked = true);

            Assert.That(asked, Is.False);
        }

        [Test]
        public void A_Team_without_refinement_states_gives_no_range_and_its_history_is_never_read()
        {
            var team = ATeam();
            KeptFor(team).States = [];

            var outlook = subject.For(team, 0);

            Assert.That(outlook.Need, Is.EqualTo(RefinementNeed.Unavailable(NeedUnavailableReason.NoRefinementStates)));
            forecastThroughputMock.Verify(service => service.StatusOf(It.IsAny<Team>(), It.IsAny<ThroughputFilterMode>()), Times.Never);
            howManySimulationMock.Verify(service => service.HowMany(It.IsAny<Throughput>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public void The_calendar_is_asked_about_the_Teams_own_cadence()
        {
            var team = ATeam();
            var cadence = RefinementCadence.Of([DayOfWeek.Thursday], 1, null);
            KeptFor(team).Cadence = cadence;

            subject.For(team, 2);

            calendarMock.Verify(calendar => calendar.FactsFor(cadence), Times.Once);
        }

        /// <summary>The range's ends, their likelihoods and the working days it covers; all null without a range.</summary>
        private static (int? Low, int? High, int? LowPercentile, int? HighPercentile, int? HorizonWorkingDays) RangeOf(RefinementOutlook outlook)
            => (outlook.Need.Range?.Low, outlook.Need.Range?.High, outlook.Need.Range?.LowPercentile, outlook.Need.Range?.HighPercentile, outlook.Need.Range?.HorizonWorkingDays);

        private void TheThroughputHistoryIsSufficient(bool sufficient)
        {
            forecastThroughputMock
                .Setup(service => service.StatusOf(It.IsAny<Team>(), It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(throughput, false, null, sufficient));
        }

        private Team ATeam()
        {
            refinementSettings.Keep(7, new RefinementSettings { States = [new RefinementStateSetting { State = "Backlog" }] });
            return new Team { Id = 7 };
        }

        private RefinementSettings KeptFor(Team team) => refinementSettings.Of(team.Id) ?? throw new AssertionException($"Team {team.Id} keeps no refinement settings.");
    }
}
