using System.Reflection;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Models
{
    [TestFixture]
    public class BlackoutPeriodRefusesInvalidRangeTest
    {
        private const string RefusalText = "Start date must be on or before end date.";

        private static readonly DateOnly LaterDay = new(2026, 4, 15);
        private static readonly DateOnly EarlierDay = new(2026, 4, 10);

        private Mock<IBlackoutPeriodStore> store = null!;
        private Mock<IDomainEventDispatcher> dispatcher = null!;
        private BlackoutPeriodService service = null!;

        [SetUp]
        public void SetUp()
        {
            store = new Mock<IBlackoutPeriodStore>();
            dispatcher = new Mock<IDomainEventDispatcher>();
            service = new BlackoutPeriodService(store.Object, new Mock<IRecurringBlackoutRuleStore>().Object, dispatcher.Object);
        }

        [Test]
        public void BuildingAPeriodWithItsStartOneDayAfterItsEnd_IsRefusedWithTheRangeText()
        {
            var refusal = Assert.Throws<ArgumentException>(() => Build(new DateOnly(2026, 4, 11), new DateOnly(2026, 4, 10), "Spring break"));

            Assert.That(refusal.Message, Is.EqualTo(RefusalText), "A period that ends before it starts must be refused with the range text the API answers today.");
        }

        [Test]
        public void BuildingAPeriodWithTheLatestDayAsStartAndTheEarliestDayAsEnd_IsRefusedWithTheRangeText()
        {
            var refusal = Assert.Throws<ArgumentException>(() => Build(DateOnly.MaxValue, DateOnly.MinValue, string.Empty));

            Assert.That(refusal.Message, Is.EqualTo(RefusalText), "The widest inverted range must be refused too.");
        }

        [TestCase("2026-04-10", "2026-04-10", "Single day")]
        [TestCase("2026-04-10", "2026-04-15", "Spring break")]
        [TestCase("0001-01-01", "0001-01-01", "")]
        [TestCase("9999-12-31", "9999-12-31", "Last day")]
        [TestCase("0001-01-01", "9999-12-31", "Everything")]
        public void BuildingAPeriodWhoseStartIsOnOrBeforeItsEnd_KeepsTheStartTheEndAndTheDescription(string start, string end, string description)
        {
            var period = Build(DateOnly.Parse(start), DateOnly.Parse(end), description);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(period.Start, Is.EqualTo(DateOnly.Parse(start)));
                Assert.That(period.End, Is.EqualTo(DateOnly.Parse(end)));
                Assert.That(period.Description, Is.EqualTo(description));
            }
        }

        [Test]
        public void ChangingAPeriodToAReplacement_TakesOverStartEndAndDescriptionAndKeepsItsId()
        {
            var existing = new BlackoutPeriod { Id = 7, Start = EarlierDay, End = EarlierDay, Description = "Old" };
            var replacement = Build(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 5), "New");

            var become = typeof(BlackoutPeriod).GetMethod("Become", BindingFlags.Public | BindingFlags.Instance, [typeof(BlackoutPeriod)]);
            Assert.That(become, Is.Not.Null, "BlackoutPeriod must offer a public Become(BlackoutPeriod replacement) that takes over start, end and description.");
            become!.Invoke(existing, [replacement]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(existing.Id, Is.EqualTo(7));
                Assert.That(existing.Start, Is.EqualTo(new DateOnly(2026, 6, 1)));
                Assert.That(existing.End, Is.EqualTo(new DateOnly(2026, 6, 5)));
                Assert.That(existing.Description, Is.EqualTo("New"));
            }
        }

        [Test]
        public async Task CreatingAPeriodWithItsStartAfterItsEnd_IsRefusedWithTheRangeTextAndNothingIsSavedOrAnnounced()
        {
            var refusal = await Assert.ThrowsAsync<ArgumentException>(async () => await service.Create(BadBody()));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.Message, Is.EqualTo(RefusalText));
                store.Verify(s => s.Add(It.IsAny<BlackoutPeriod>()), Times.Never);
                store.Verify(s => s.Save(), Times.Never);
                dispatcher.Verify(d => d.PublishAsync(It.IsAny<BlackoutConfigurationChanged>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public async Task ChangingAnExistingPeriodToAStartAfterItsEnd_IsRefusedWithTheRangeTextAndTheStoredPeriodStaysAsItWas()
        {
            var stored = new BlackoutPeriod { Id = 3, Start = EarlierDay, End = LaterDay, Description = "Stored" };
            store.Setup(s => s.FindById(3)).Returns(stored);

            var refusal = await Assert.ThrowsAsync<ArgumentException>(async () => await service.Update(3, BadBody()));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.Message, Is.EqualTo(RefusalText));
                Assert.That(stored.Start, Is.EqualTo(EarlierDay));
                Assert.That(stored.End, Is.EqualTo(LaterDay));
                Assert.That(stored.Description, Is.EqualTo("Stored"));
                store.Verify(s => s.Save(), Times.Never);
                dispatcher.Verify(d => d.PublishAsync(It.IsAny<BlackoutConfigurationChanged>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public async Task ChangingAPeriodNoStoreHoldsToAStartAfterItsEnd_IsRefusedForTheRangeAndNotAsNotFound()
        {
            var refusal = await Assert.ThrowsAsync<ArgumentException>(async () => await service.Update(99, BadBody()));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.Message, Is.EqualTo(RefusalText), "A bad range is refused before the id is looked up, so the API answers 400 and not 404.");
                store.Verify(s => s.FindById(It.IsAny<int>()), Times.Never);
                store.Verify(s => s.Save(), Times.Never);
            }
        }

        private static BlackoutPeriodDto BadBody() => new() { Start = LaterDay, End = EarlierDay, Description = "Invalid" };

        private static BlackoutPeriod Build(DateOnly start, DateOnly end, string description)
        {
            var constructor = typeof(BlackoutPeriod).GetConstructor([typeof(DateOnly), typeof(DateOnly), typeof(string)]);
            Assert.That(constructor, Is.Not.Null, "BlackoutPeriod must offer a public constructor (DateOnly start, DateOnly end, string description) that refuses a start after the end.");

            try
            {
                return (BlackoutPeriod)constructor!.Invoke([start, end, description]);
            }
            catch (TargetInvocationException wrapped) when (wrapped.InnerException is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(wrapped.InnerException).Throw();
                throw;
            }
        }
    }
}
