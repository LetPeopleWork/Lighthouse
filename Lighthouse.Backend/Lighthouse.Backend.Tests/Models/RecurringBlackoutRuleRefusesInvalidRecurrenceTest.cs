using System.Reflection;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Moq;

namespace Lighthouse.Backend.Tests.Models
{
    [TestFixture]
    public class RecurringBlackoutRuleRefusesInvalidRecurrenceTest
    {
        private const string WeekdayText = "Select at least one weekday for the rule to repeat on.";
        private const string IntervalText = "Repeat interval must be at least 1 week.";
        private const string EndText = "End date must be on or after the start date.";

        private static readonly DateOnly Monday = new(2026, 4, 6);
        private static readonly DateOnly EarlierDay = new(2026, 4, 1);

        private Mock<IRecurringBlackoutRuleStore> store = null!;
        private Mock<IDomainEventDispatcher> dispatcher = null!;
        private RecurringBlackoutRuleService service = null!;

        [SetUp]
        public void SetUp()
        {
            store = new Mock<IRecurringBlackoutRuleStore>();
            dispatcher = new Mock<IDomainEventDispatcher>();
            service = new RecurringBlackoutRuleService(store.Object, dispatcher.Object);
        }

        [TestCase(0, 2, "2026-04-10", WeekdayText, TestName = "BuildingARuleWithNoWeekday_IsRefusedWithTheWeekdayText")]
        [TestCase(1, 0, "2026-04-10", IntervalText, TestName = "BuildingARuleWithAnIntervalOfZero_IsRefusedWithTheIntervalText")]
        [TestCase(1, -3, "2026-04-10", IntervalText, TestName = "BuildingARuleWithANegativeInterval_IsRefusedWithTheIntervalText")]
        [TestCase(1, 2, "2026-04-05", EndText, TestName = "BuildingARuleWhoseEndIsOneDayBeforeItsStart_IsRefusedWithTheEndText")]
        [TestCase(0, 0, "2026-04-10", WeekdayText, TestName = "BuildingARuleWithNoWeekdayAndAnIntervalOfZero_IsRefusedWithTheWeekdayText")]
        [TestCase(0, 2, "2026-04-05", WeekdayText, TestName = "BuildingARuleWithNoWeekdayAndAnEndBeforeItsStart_IsRefusedWithTheWeekdayText")]
        [TestCase(1, 0, "2026-04-05", IntervalText, TestName = "BuildingARuleWithAnIntervalOfZeroAndAnEndBeforeItsStart_IsRefusedWithTheIntervalText")]
        [TestCase(0, 0, "2026-04-05", WeekdayText, TestName = "BuildingARuleWithAllThreeDefects_IsRefusedWithTheWeekdayText")]
        public void BuildingAnInvalidRule_IsRefusedWithTheTextOfTheFirstFailingCheck(int weekdayCount, int interval, string end, string expectedText)
        {
            var refusal = Assert.Throws<ArgumentException>(() => Build(WeekdaysOf(weekdayCount), interval, Monday, DateOnly.Parse(end), "Invalid"));

            Assert.That(refusal.Message, Is.EqualTo(expectedText), "The first failing check, in the order weekday, interval, end, decides the text the API answers today.");
        }

        [TestCase("2026-04-06", TestName = "BuildingARuleWhoseEndIsItsStart_KeepsAllValues")]
        [TestCase("2026-06-01", TestName = "BuildingARuleWithALaterEnd_KeepsAllValues")]
        [TestCase(null, TestName = "BuildingARuleWithNoEnd_KeepsAllValues")]
        public void BuildingAValidRule_KeepsTheWeekdaysTheIntervalTheStartTheEndAndTheDescription(string? end)
        {
            DateOnly? endDay = end is null ? null : DateOnly.Parse(end);

            var rule = Build([DayOfWeek.Friday, DayOfWeek.Monday], 1, Monday, endDay, "Quarter close");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rule.Weekdays, Is.EqualTo(new[] { DayOfWeek.Friday, DayOfWeek.Monday }));
                Assert.That(rule.IntervalWeeks, Is.EqualTo(1));
                Assert.That(rule.Start, Is.EqualTo(Monday));
                Assert.That(rule.End, Is.EqualTo(endDay));
                Assert.That(rule.Description, Is.EqualTo("Quarter close"));
            }
        }

        [Test]
        public void BuildingARuleFromAList_DoesNotFollowLaterChangesToThatList()
        {
            var callerList = new List<DayOfWeek> { DayOfWeek.Monday };
            var rule = Build(callerList, 2, Monday, null, "Copy");

            callerList.Add(DayOfWeek.Sunday);

            Assert.That(rule.Weekdays, Is.EqualTo(new[] { DayOfWeek.Monday }), "The rule must hold its own copy of the weekdays, so a caller changing its list cannot change the rule.");
        }

        [Test]
        public void ChangingARuleToAReplacement_TakesOverEveryValueKeepsItsIdAndDoesNotShareTheWeekdayList()
        {
            var existing = new RecurringBlackoutRule { Id = 7, Weekdays = [DayOfWeek.Monday], IntervalWeeks = 1, Start = EarlierDay, End = EarlierDay, Description = "Old" };
            var replacement = Build([DayOfWeek.Tuesday, DayOfWeek.Thursday], 3, Monday, new DateOnly(2026, 6, 1), "New");

            var become = typeof(RecurringBlackoutRule).GetMethod("Become", BindingFlags.Public | BindingFlags.Instance, [typeof(RecurringBlackoutRule)]);
            Assert.That(become, Is.Not.Null, "RecurringBlackoutRule must offer a public Become(RecurringBlackoutRule replacement) that takes over weekdays, interval, start, end and description.");
            become!.Invoke(existing, [replacement]);
            replacement.Weekdays.Add(DayOfWeek.Sunday);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(existing.Id, Is.EqualTo(7));
                Assert.That(existing.Weekdays, Is.EqualTo(new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday }));
                Assert.That(existing.IntervalWeeks, Is.EqualTo(3));
                Assert.That(existing.Start, Is.EqualTo(Monday));
                Assert.That(existing.End, Is.EqualTo(new DateOnly(2026, 6, 1)));
                Assert.That(existing.Description, Is.EqualTo("New"));
            }
        }

        [TestCase(1, "2026-04-01", EndText, TestName = "ChangingARule_IsRefusedBeforeTheRuleIsLookedUp_GivenAnEndBeforeItsStart")]
        [TestCase(0, "2026-04-10", IntervalText, TestName = "ChangingARule_IsRefusedBeforeTheRuleIsLookedUp_GivenAnIntervalOfZero")]
        public async Task ChangingARule_IsRefusedBeforeTheRuleIsLookedUp(int interval, string end, string expectedText)
        {
            var body = new RecurringBlackoutRuleDto { Weekdays = [DayOfWeek.Monday], IntervalWeeks = interval, Start = Monday, End = DateOnly.Parse(end), Description = "Invalid" };

            var refusal = await Assert.ThrowsAsync<ArgumentException>(async () => await service.Update(99, body));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.Message, Is.EqualTo(expectedText), "A bad body is refused before the id is looked up, so the API answers 400 and not 404.");
                store.Verify(s => s.FindById(It.IsAny<int>()), Times.Never);
                store.Verify(s => s.Save(), Times.Never);
                dispatcher.Verify(d => d.PublishAsync(It.IsAny<BlackoutConfigurationChanged>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        private static List<DayOfWeek> WeekdaysOf(int count) => [.. Enum.GetValues<DayOfWeek>().Take(count)];

        private static RecurringBlackoutRule Build(IEnumerable<DayOfWeek> weekdays, int interval, DateOnly start, DateOnly? end, string description)
        {
            var constructor = typeof(RecurringBlackoutRule).GetConstructor([typeof(IEnumerable<DayOfWeek>), typeof(int), typeof(DateOnly), typeof(DateOnly?), typeof(string)]);
            Assert.That(constructor, Is.Not.Null, "RecurringBlackoutRule must offer a public constructor (IEnumerable<DayOfWeek> weekdays, int intervalWeeks, DateOnly start, DateOnly? end, string description) that refuses no weekday, an interval below one and an end before the start.");

            try
            {
                return (RecurringBlackoutRule)constructor!.Invoke([weekdays, interval, start, end, description]);
            }
            catch (TargetInvocationException wrapped) when (wrapped.InnerException is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(wrapped.InnerException).Throw();
                throw;
            }
        }
    }
}
