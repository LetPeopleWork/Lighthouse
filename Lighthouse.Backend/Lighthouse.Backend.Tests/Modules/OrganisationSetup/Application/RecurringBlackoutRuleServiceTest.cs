using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application
{
    [TestFixture]
    public class RecurringBlackoutRuleServiceTest
    {
        private Mock<IRecurringBlackoutRuleStore> repositoryMock;
        private Mock<IDomainEventDispatcher> dispatcherMock;

        [SetUp]
        public void SetUp()
        {
            repositoryMock = new Mock<IRecurringBlackoutRuleStore>();
            dispatcherMock = new Mock<IDomainEventDispatcher>();
        }

        [Test]
        public void Constructor_NullRepository_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new RecurringBlackoutRuleService(null!, dispatcherMock.Object, Licensed(premium: true)));
        }

        private static CalendarWriteOutcome<RecurringBlackoutRuleDto> Refused(string sentence)
            => new CalendarWriteOutcome<RecurringBlackoutRuleDto>.NotAccepted(sentence);

        [Test]
        public async Task Without_Premium_no_change_is_stored_or_announced()
        {
            repositoryMock.Setup(r => r.FindById(1)).Returns(CreateRule(id: 1, start: new DateOnly(2026, 6, 1)));
            repositoryMock.Setup(r => r.Exists(1)).Returns(true);
            var subject = new RecurringBlackoutRuleService(repositoryMock.Object, dispatcherMock.Object, Licensed(premium: false));

            var created = await subject.Create(ValidDto());
            var updated = await subject.Update(1, ValidDto());
            var deleted = await subject.Delete(1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(created, Is.InstanceOf<CalendarWriteOutcome<RecurringBlackoutRuleDto>.NotPremium>());
                Assert.That(updated, Is.InstanceOf<CalendarWriteOutcome<RecurringBlackoutRuleDto>.NotPremium>());
                Assert.That(deleted, Is.InstanceOf<CalendarWriteOutcome<int>.NotPremium>());
                repositoryMock.Verify(r => r.Save(), Times.Never);
                VerifyBlackoutConfigurationChangedPublished(Times.Never());
            }
        }

        private void VerifyBlackoutConfigurationChangedPublished(Times times)
        {
            dispatcherMock.Verify(
                d => d.PublishAsync(It.IsAny<BlackoutConfigurationChanged>(), It.IsAny<CancellationToken>()),
                times);
        }

        [Test]
        public void GetAll_OrdersByStartThenById()
        {
            var rules = new[]
            {
                CreateRule(id: 3, start: new DateOnly(2026, 6, 10)),
                CreateRule(id: 1, start: new DateOnly(2026, 6, 5)),
                CreateRule(id: 5, start: new DateOnly(2026, 6, 5)),
                CreateRule(id: 2, start: new DateOnly(2026, 6, 1)),
            };
            repositoryMock.Setup(r => r.GetAll()).Returns(rules);

            var result = CreateSubject().GetAll().ToList();

            Assert.That(result.Select(dto => dto.Id), Is.EqualTo(new int?[] { 2, 1, 5, 3 }));
        }

        [Test]
        public async Task Create_ValidDto_AddsRuleAndSaves()
        {
            RecurringBlackoutRule? added = null;
            repositoryMock.Setup(r => r.Add(It.IsAny<RecurringBlackoutRule>()))
                .Callback<RecurringBlackoutRule>(rule => added = rule);

            var dto = ValidDto();

            var result = await CreateSubject().Create(dto);

            using (Assert.EnterMultipleScope())
            {
                repositoryMock.Verify(r => r.Add(It.IsAny<RecurringBlackoutRule>()), Times.Once);
                repositoryMock.Verify(r => r.Save(), Times.Once);
                Assert.That(added!.Start, Is.EqualTo(dto.Start));
                Assert.That(Written(result).IntervalWeeks, Is.EqualTo(dto.IntervalWeeks));
                VerifyBlackoutConfigurationChangedPublished(Times.Once());
            }
        }

        [TestCase(0, "Select at least one weekday for the rule to repeat on.", false)]
        [TestCase(1, "Repeat interval must be at least 1 week.", true)]
        public async Task Create_InvalidDto_IsRefusedAndDoesNotPersist(int weekdayCount, string expectedMessage, bool zeroInterval)
        {
            var dto = ValidDto();
            dto.Weekdays = weekdayCount == 0 ? [] : [DayOfWeek.Monday];
            dto.IntervalWeeks = zeroInterval ? 0 : dto.IntervalWeeks;

            var outcome = await CreateSubject().Create(dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(Refused(expectedMessage)));
                repositoryMock.Verify(r => r.Add(It.IsAny<RecurringBlackoutRule>()), Times.Never);
                repositoryMock.Verify(r => r.Save(), Times.Never);
                VerifyBlackoutConfigurationChangedPublished(Times.Never());
            }
        }

        [Test]
        public async Task Create_EndBeforeStart_IsRefused()
        {
            var dto = ValidDto();
            dto.Start = new DateOnly(2026, 6, 10);
            dto.End = new DateOnly(2026, 6, 1);

            var outcome = await CreateSubject().Create(dto);

            Assert.That(outcome, Is.EqualTo(Refused("End date must be on or after the start date.")));
        }

        [Test]
        public async Task Create_MinimumIntervalAndSingleDayRange_IsAccepted()
        {
            var dto = ValidDto();
            dto.IntervalWeeks = 1;
            dto.Start = new DateOnly(2026, 6, 1);
            dto.End = new DateOnly(2026, 6, 1);

            var result = await CreateSubject().Create(dto);

            using (Assert.EnterMultipleScope())
            {
                repositoryMock.Verify(r => r.Add(It.IsAny<RecurringBlackoutRule>()), Times.Once);
                repositoryMock.Verify(r => r.Save(), Times.Once);
                Assert.That(Written(result).IntervalWeeks, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task Update_ExistingRule_AppliesChangesAndSaves()
        {
            var existing = CreateRule(id: 7, start: new DateOnly(2026, 6, 1));
            repositoryMock.Setup(r => r.FindById(7)).Returns(existing);

            var dto = ValidDto();
            dto.Weekdays = [DayOfWeek.Tuesday, DayOfWeek.Thursday];
            dto.IntervalWeeks = 3;
            dto.Start = new DateOnly(2026, 7, 1);
            dto.End = new DateOnly(2026, 12, 1);
            dto.Description = "Updated rule";

            var result = await CreateSubject().Update(7, dto);

            using (Assert.EnterMultipleScope())
            {
                repositoryMock.Verify(r => r.Save(), Times.Once);
                Assert.That(existing.Weekdays, Is.EqualTo(new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday }));
                Assert.That(existing.IntervalWeeks, Is.EqualTo(3));
                Assert.That(existing.Start, Is.EqualTo(new DateOnly(2026, 7, 1)));
                Assert.That(existing.End, Is.EqualTo(new DateOnly(2026, 12, 1)));
                Assert.That(existing.Description, Is.EqualTo("Updated rule"));
                Assert.That(Written(result).Id, Is.EqualTo(7));
                VerifyBlackoutConfigurationChangedPublished(Times.Once());
            }
        }

        [Test]
        public async Task Update_InvalidDto_IsRefusedBeforeTouchingRepository()
        {
            var dto = ValidDto();
            dto.Weekdays = [];

            var outcome = await CreateSubject().Update(1, dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(Refused("Select at least one weekday for the rule to repeat on.")));
                repositoryMock.Verify(r => r.FindById(It.IsAny<int>()), Times.Never);
                repositoryMock.Verify(r => r.Save(), Times.Never);
                VerifyBlackoutConfigurationChangedPublished(Times.Never());
            }
        }

        [Test]
        public async Task Update_UnknownId_IsNotFoundWithId()
        {
            repositoryMock.Setup(r => r.FindById(42)).Returns((RecurringBlackoutRule?)null);

            var outcome = await CreateSubject().Update(42, ValidDto());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new CalendarWriteOutcome<RecurringBlackoutRuleDto>.NotFound("Recurring blackout rule with id 42 not found.")));
                repositoryMock.Verify(r => r.Save(), Times.Never);
                VerifyBlackoutConfigurationChangedPublished(Times.Never());
            }
        }

        [Test]
        public async Task Delete_ExistingRule_RemovesAndSaves()
        {
            repositoryMock.Setup(r => r.Exists(9)).Returns(true);

            await CreateSubject().Delete(9);

            using (Assert.EnterMultipleScope())
            {
                repositoryMock.Verify(r => r.Remove(9), Times.Once);
                repositoryMock.Verify(r => r.Save(), Times.Once);
                VerifyBlackoutConfigurationChangedPublished(Times.Once());
            }
        }

        [Test]
        public async Task Delete_UnknownId_IsNotFoundWithId()
        {
            repositoryMock.Setup(r => r.Exists(55)).Returns(false);

            var outcome = await CreateSubject().Delete(55);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new CalendarWriteOutcome<int>.NotFound("Recurring blackout rule with id 55 not found.")));
                repositoryMock.Verify(r => r.Remove(It.IsAny<int>()), Times.Never);
                repositoryMock.Verify(r => r.Save(), Times.Never);
                VerifyBlackoutConfigurationChangedPublished(Times.Never());
            }
        }

        private RecurringBlackoutRuleService CreateSubject()
        {
            return new RecurringBlackoutRuleService(repositoryMock.Object, dispatcherMock.Object, Licensed(premium: true));
        }

        private static SetUpLicence Licensed(bool premium)
            => new(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures() == premium));

        private static RecurringBlackoutRule CreateRule(int id, DateOnly start)
        {
            return new RecurringBlackoutRule([DayOfWeek.Monday], 1, start, null, $"Rule {id}") { Id = id };
        }

        private static RecurringBlackoutRuleDto Written(CalendarWriteOutcome<RecurringBlackoutRuleDto> outcome)
            => ((CalendarWriteOutcome<RecurringBlackoutRuleDto>.Written)outcome).Entry;

        private static RecurringBlackoutRuleDto ValidDto()
        {
            return new RecurringBlackoutRuleDto
            {
                Weekdays = [DayOfWeek.Monday],
                IntervalWeeks = 2,
                Start = new DateOnly(2026, 6, 1),
                End = null,
                Description = "Rule",
            };
        }
    }
}
