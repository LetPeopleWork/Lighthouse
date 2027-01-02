using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application
{
    [TestFixture]
    public class BlackoutPeriodServiceTest
    {
        private static readonly int[] OneOffPeriodIds = [1, 2];

        private BlackoutPeriodService subject;
        private Mock<IBlackoutPeriodStore> repositoryMock;
        private Mock<IRecurringBlackoutRuleStore> recurringRuleRepositoryMock;
        private Mock<IDomainEventDispatcher> dispatcherMock;
        private readonly List<BlackoutPeriod> blackoutPeriods = [];
        private readonly List<RecurringBlackoutRule> recurringRules = [];

        [SetUp]
        public void SetUp()
        {
            blackoutPeriods.Clear();
            recurringRules.Clear();

            repositoryMock = new Mock<IBlackoutPeriodStore>();
            repositoryMock.Setup(r => r.GetAll())
                .Returns(blackoutPeriods.AsQueryable());
            repositoryMock.Setup(r => r.FindById(It.IsAny<int>()))
                .Returns((int id) => blackoutPeriods.SingleOrDefault(bp => bp.Id == id));

            recurringRuleRepositoryMock = new Mock<IRecurringBlackoutRuleStore>();
            recurringRuleRepositoryMock.Setup(r => r.GetAll())
                .Returns(recurringRules.AsQueryable());

            dispatcherMock = new Mock<IDomainEventDispatcher>();

            subject = new BlackoutPeriodService(repositoryMock.Object, recurringRuleRepositoryMock.Object, dispatcherMock.Object, Licensed(premium: true));
        }

        private static SetUpLicence Licensed(bool premium)
            => new(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures() == premium));

        private static BlackoutPeriod Written(CalendarWriteOutcome<BlackoutPeriod> outcome)
            => ((CalendarWriteOutcome<BlackoutPeriod>.Written)outcome).Entry;

        [Test]
        public async Task Without_Premium_no_change_is_stored_or_announced()
        {
            blackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 5), "Kept") { Id = 1 });
            repositoryMock.Setup(r => r.Exists(1)).Returns(true);
            var unlicensed = new BlackoutPeriodService(repositoryMock.Object, recurringRuleRepositoryMock.Object, dispatcherMock.Object, Licensed(premium: false));
            var dto = new BlackoutPeriodDto { Start = new DateOnly(2026, 2, 1), End = new DateOnly(2026, 2, 2) };

            var created = await unlicensed.Create(dto);
            var updated = await unlicensed.Update(1, dto);
            var deleted = await unlicensed.Delete(1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(created, Is.InstanceOf<CalendarWriteOutcome<BlackoutPeriod>.NotPremium>());
                Assert.That(updated, Is.InstanceOf<CalendarWriteOutcome<BlackoutPeriod>.NotPremium>());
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
        public void GetAll_NoPeriods_ReturnsEmpty()
        {
            var result = subject.GetAll();

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void GetAll_WithPeriods_ReturnsOrderedByStartThenEnd()
        {
            blackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 5), string.Empty) { Id = 1 });
            blackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 3), string.Empty) { Id = 2 });
            blackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 2), string.Empty) { Id = 3 });

            var result = subject.GetAll().ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Has.Count.EqualTo(3));
                Assert.That(result[0].Id, Is.EqualTo(3));
                Assert.That(result[1].Id, Is.EqualTo(2));
                Assert.That(result[2].Id, Is.EqualTo(1));
            }
        }

        [Test]
        public void GetEffectiveBlackoutDays_NoRecurringRules_ReturnsExactlyTheOneOffPeriods()
        {
            blackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 5), string.Empty) { Id = 1 });
            blackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 6, 10), new DateOnly(2026, 6, 12), string.Empty) { Id = 2 });

            var result = subject.GetEffectiveBlackoutDays(
                new DateTime(2026, 6, 1), new DateTime(2026, 6, 30));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Has.Count.EqualTo(2));
                Assert.That(result.Select(bp => bp.Id), Is.EquivalentTo(OneOffPeriodIds));
            }
        }

        [Test]
        public void GetEffectiveBlackoutDays_WithRecurringWeekendRule_UnionsMaterializedSingleDayPeriodsWithinTheWindow()
        {
            blackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 1), string.Empty) { Id = 1 });
            recurringRules.Add(new RecurringBlackoutRule([DayOfWeek.Saturday, DayOfWeek.Sunday], 1, new DateOnly(2026, 6, 1), null, "Weekends"));

            var result = subject.GetEffectiveBlackoutDays(
                new DateTime(2026, 6, 1), new DateTime(2026, 6, 14));

            var materializedWeekendDays = result.Where(bp => bp.Id == 0).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Any(bp => bp.Id == 1), Is.True);
                Assert.That(materializedWeekendDays, Is.Not.Empty);
                Assert.That(materializedWeekendDays.All(bp => bp.Start == bp.End), Is.True);
                Assert.That(
                    materializedWeekendDays.All(bp => bp.Start.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday),
                    Is.True);
            }
        }

        [Test]
        public async Task Create_ValidDto_AddsToPersistence()
        {
            var dto = new BlackoutPeriodDto
            {
                Start = new DateOnly(2026, 4, 10),
                End = new DateOnly(2026, 4, 15),
                Description = "Spring break"
            };

            var result = Written(await subject.Create(dto));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Start, Is.EqualTo(new DateOnly(2026, 4, 10)));
                Assert.That(result.End, Is.EqualTo(new DateOnly(2026, 4, 15)));
                Assert.That(result.Description, Is.EqualTo("Spring break"));

                repositoryMock.Verify(r => r.Add(It.Is<BlackoutPeriod>(
                    bp => bp.Start == new DateOnly(2026, 4, 10) &&
                          bp.End == new DateOnly(2026, 4, 15) &&
                          bp.Description == "Spring break")), Times.Once);
                repositoryMock.Verify(r => r.Save(), Times.Once);
                VerifyBlackoutConfigurationChangedPublished(Times.Once());
            }
        }

        [Test]
        public async Task A_change_is_stored_before_it_is_announced()
        {
            var storedWhenAnnounced = false;
            var stored = false;
            repositoryMock.Setup(r => r.Save()).Callback(() => stored = true).Returns(Task.CompletedTask);
            dispatcherMock.Setup(d => d.PublishAsync(It.IsAny<BlackoutConfigurationChanged>(), It.IsAny<CancellationToken>()))
                .Callback(() => storedWhenAnnounced = stored)
                .Returns(Task.CompletedTask);

            await subject.Create(new BlackoutPeriodDto { Start = new DateOnly(2026, 4, 10), End = new DateOnly(2026, 4, 15) });

            Assert.That(storedWhenAnnounced, Is.True);
        }

        [Test]
        public async Task Create_StartAfterEnd_IsRefused()
        {
            var dto = new BlackoutPeriodDto
            {
                Start = new DateOnly(2026, 4, 15),
                End = new DateOnly(2026, 4, 10),
                Description = "Invalid"
            };

            var outcome = await subject.Create(dto);

            Assert.That(outcome, Is.EqualTo(new CalendarWriteOutcome<BlackoutPeriod>.NotAccepted("Start date must be on or before end date.")));

            VerifyBlackoutConfigurationChangedPublished(Times.Never());
        }

        [Test]
        public async Task Create_StartEqualsEnd_Succeeds()
        {
            var dto = new BlackoutPeriodDto
            {
                Start = new DateOnly(2026, 4, 10),
                End = new DateOnly(2026, 4, 10),
                Description = "Single day"
            };

            var result = Written(await subject.Create(dto));

            Assert.That(result.Start, Is.EqualTo(result.End));
        }

        [Test]
        public async Task Update_ValidDto_UpdatesExistingPeriod()
        {
            var existing = new BlackoutPeriod(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 5), "Old") { Id = 1 };
            blackoutPeriods.Add(existing);

            var dto = new BlackoutPeriodDto
            {
                Start = new DateOnly(2026, 2, 1),
                End = new DateOnly(2026, 2, 10),
                Description = "Updated"
            };

            var result = Written(await subject.Update(1, dto));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Start, Is.EqualTo(new DateOnly(2026, 2, 1)));
                Assert.That(result.End, Is.EqualTo(new DateOnly(2026, 2, 10)));
                Assert.That(result.Description, Is.EqualTo("Updated"));

                repositoryMock.Verify(r => r.Save(), Times.Once);
                VerifyBlackoutConfigurationChangedPublished(Times.Once());
            }
        }

        [Test]
        public async Task Update_NonExistingId_IsNotFound()
        {
            var dto = new BlackoutPeriodDto
            {
                Start = new DateOnly(2026, 2, 1),
                End = new DateOnly(2026, 2, 10)
            };

            var outcome = await subject.Update(999, dto);

            Assert.That(outcome, Is.EqualTo(new CalendarWriteOutcome<BlackoutPeriod>.NotFound("Blackout period with id 999 not found.")));
        }

        [Test]
        public async Task Update_StartAfterEnd_IsRefused()
        {
            blackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 5), string.Empty) { Id = 1 });

            var dto = new BlackoutPeriodDto
            {
                Start = new DateOnly(2026, 4, 15),
                End = new DateOnly(2026, 4, 10)
            };

            var outcome = await subject.Update(1, dto);

            Assert.That(outcome, Is.EqualTo(new CalendarWriteOutcome<BlackoutPeriod>.NotAccepted("Start date must be on or before end date.")));
        }

        [Test]
        public async Task Delete_ExistingId_RemovesFromPersistence()
        {
            blackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 5), string.Empty) { Id = 1 });
            repositoryMock.Setup(r => r.Exists(1)).Returns(true);

            await subject.Delete(1);

            using (Assert.EnterMultipleScope())
            {
                repositoryMock.Verify(r => r.Remove(1), Times.Once);
                repositoryMock.Verify(r => r.Save(), Times.Once);
                VerifyBlackoutConfigurationChangedPublished(Times.Once());
            }
        }

        [Test]
        public async Task Delete_NonExistingId_IsNotFound()
        {
            repositoryMock.Setup(r => r.Exists(999)).Returns(false);

            var outcome = await subject.Delete(999);

            Assert.That(outcome, Is.EqualTo(new CalendarWriteOutcome<int>.NotFound("Blackout period with id 999 not found.")));

            VerifyBlackoutConfigurationChangedPublished(Times.Never());
        }
    }
}
