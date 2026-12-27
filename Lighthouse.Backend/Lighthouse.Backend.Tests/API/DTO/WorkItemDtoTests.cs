using System.Text.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Models.Staleness;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.DTO
{
    [TestFixture]
    [Category("epic-5074-blocked-items")]
    public class WorkItemDtoTests
    {
        // The instance is 14 hours ahead, so 11:00 UTC is already the next day there and 09:00 UTC is not.
        private static readonly FakeLighthouseClock ClockFarAhead =
            new(new DateTimeOffset(2026, 6, 20, 0, 0, 0, TimeSpan.Zero), TestZones.FarAheadOfUtc);

        [Test]
        public void The_days_of_an_item_are_those_of_the_instance()
        {
            var workItem = AnItem(StateCategories.Done, new DateTime(2026, 6, 9, 11, 0, 0, DateTimeKind.Utc));
            workItem.ClosedDate = new DateTime(2026, 6, 12, 9, 0, 0, DateTimeKind.Utc);
            workItem.CurrentStateEnteredAt = new DateTime(2026, 6, 12, 11, 0, 0, DateTimeKind.Utc);

            var dto = new WorkItemDto(workItem, ClockFarAhead, isBlocked: false);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dto.StartedDay, Is.EqualTo(new DateOnly(2026, 6, 10)));
                Assert.That(dto.ClosedDay, Is.EqualTo(new DateOnly(2026, 6, 12)));
                Assert.That(dto.CurrentStateEnteredDay, Is.EqualTo(new DateOnly(2026, 6, 13)));
            }
        }

        [Test]
        public void The_days_follow_the_state_and_entry_shown_for_a_past_day()
        {
            var workItem = AnItem(StateCategories.Done, new DateTime(2026, 6, 9, 11, 0, 0, DateTimeKind.Utc));
            var entered = new DateTime(2026, 6, 10, 11, 0, 0, DateTimeKind.Utc);

            var doing = new WorkItemDto(workItem, ClockFarAhead, false, [], null, new DateTime(2026, 6, 12, 0, 0, 0, DateTimeKind.Utc), new StateAsOf("In Progress", StateCategories.Doing, entered));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(doing.StartedDay, Is.EqualTo(new DateOnly(2026, 6, 10)));
                Assert.That(doing.WorkItemAge, Is.EqualTo(3));
                Assert.That(doing.CurrentStateEnteredDay, Is.EqualTo(new DateOnly(2026, 6, 11)));
                Assert.That(doing.ClosedDay, Is.Null);
            }
        }

        [Test]
        public void A_state_handed_over_without_a_day_is_shown_while_the_age_stays_that_of_today()
        {
            var workItem = AnItem(StateCategories.Doing, new DateTime(2026, 6, 9, 11, 0, 0, DateTimeKind.Utc));
            var entered = new DateTime(2026, 6, 10, 11, 0, 0, DateTimeKind.Utc);

            var dto = new WorkItemDto(workItem, ClockFarAhead, false, [], null, asOf: null, new StateAsOf("Released", StateCategories.Done, entered));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dto.State, Is.EqualTo("Released"));
                Assert.That(dto.StateCategory, Is.EqualTo(StateCategories.Done));
                Assert.That(dto.CurrentStateEnteredAt, Is.EqualTo(entered));
                Assert.That(dto.WorkItemAge, Is.EqualTo(11));
            }
        }

        private static WorkItem AnItem(StateCategories category, DateTime startedAt) => new()
        {
            Name = "Night Item",
            ReferenceId = "PHX-9",
            State = "Done",
            StateCategory = category,
            StartedDate = startedAt,
        };

        [Test]
        public void Approximate_IsFalse_ByDefault()
        {
            var workItem = new WorkItem
            {
                Name = "Test Item",
                ReferenceId = "PHX-1",
                State = "In Progress",
                StateCategory = StateCategories.Doing,
            };

            var dto = new WorkItemDto(workItem, TestToday.Clock, isBlocked: false);

            Assert.That(dto.Approximate, Is.False,
                "Approximate must be false by default for non-extrapolated items");
        }

        [Test]
        public void Approximate_PersistsFalse_WhenBlockedSinceProvided()
        {
            var workItem = new WorkItem
            {
                Name = "Blocked Item",
                ReferenceId = "PHX-2",
                State = "Blocked",
                StateCategory = StateCategories.Doing,
                CurrentStateEnteredAt = new DateTime(2026, 6, 10, 8, 0, 0, DateTimeKind.Utc),
            };

            var blockedSince = new DateTime(2026, 6, 10, 8, 0, 0, DateTimeKind.Utc);
            var dto = new WorkItemDto(workItem, TestToday.Clock, isBlocked: true, [], blockedSince);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dto.Approximate, Is.False,
                    "Approximate must remain false even when blockedSince is provided");
                Assert.That(dto.IsBlocked, Is.True);
                Assert.That(dto.BlockedSince, Is.EqualTo(blockedSince));
                Assert.That(dto.BlockedSince, Is.Not.Null);
            }
        }

        [Test]
        public void BlockedSince_IsNull_WhenItemIsNotBlocked()
        {
            var workItem = new WorkItem
            {
                Name = "Active Item",
                ReferenceId = "PHX-3",
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                CurrentStateEnteredAt = new DateTime(2026, 6, 1, 8, 0, 0, DateTimeKind.Utc),
            };

            var dto = new WorkItemDto(workItem, TestToday.Clock, isBlocked: false, [], null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dto.IsBlocked, Is.False);
                Assert.That(dto.BlockedSince, Is.Null);
                Assert.That(dto.Approximate, Is.False);
            }
        }

        [Test]
        [Category("story-6247")]
        public void CarryStaleness_JudgesTheStateAndBlockedStartTheDtoCarries()
        {
            var enteredAndBlocked = new DateTime(2026, 6, 1, 8, 0, 0, DateTimeKind.Utc);
            var workItem = new WorkItem
            {
                Name = "Blocked Item",
                ReferenceId = "PHX-4",
                State = "Blocked",
                StateCategory = StateCategories.Doing,
                CurrentStateEnteredAt = enteredAndBlocked,
            };
            var team = new Team { StalenessThresholdDays = 5, BlockedStalenessThresholdDays = 3 };
            var dto = new WorkItemDto(workItem, TestToday.Clock, isBlocked: true, [], enteredAndBlocked);

            var row = FlowItem.Of(workItem, TestToday.Clock).Blocked(true, enteredAndBlocked).JudgedBy(StalenessPolicy.For(team)).OnDay(new DateOnly(2026, 6, 10));

            dto.CarryStaleness(row);

            var expectedReasons = new List<StaleReasonDto>
            {
                new(StaleReasonKind.BlockedDuration, 10, null),
                new(StaleReasonKind.TimeInStateWhileBlocked, 10, "Blocked"),
            };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(JsonSerializer.Serialize(dto.StaleReasons![0], JsonSerializerOptions.Web), Does.Not.Contain("stateName"), "Blocked time belongs to no state, so the wire leaves the name off.");
                Assert.That(dto.IsStale, Is.True);
                Assert.That(dto.StaleReasons, Is.EqualTo(expectedReasons));
            }
        }

        [Test]
        public void StartedDate_FallsBackToCreatedDate_WhenAnItemInProgressHasNoStartDate()
        {
            var created = new DateTime(2026, 5, 4, 9, 0, 0, DateTimeKind.Utc);
            var workItem = AnItem(StateCategories.Doing, created, startedDate: null);

            var dto = new WorkItemDto(workItem, TestToday.Clock, isBlocked: false);

            Assert.That(dto.StartedDate, Is.EqualTo(created),
                "An in-progress item without a start date must reach the client with its created date as start date, the date its age is counted from; otherwise the client sums NaN.");
        }

        [Test]
        public void StartedDate_KeepsTheItemsOwnStartDate_WhenItHasOne()
        {
            var created = new DateTime(2026, 5, 4, 9, 0, 0, DateTimeKind.Utc);
            var started = new DateTime(2026, 5, 8, 9, 0, 0, DateTimeKind.Utc);
            var workItem = AnItem(StateCategories.Doing, created, started);

            var dto = new WorkItemDto(workItem, TestToday.Clock, isBlocked: false);

            Assert.That(dto.StartedDate, Is.EqualTo(started),
                "An item that has a start date keeps it; the created date is only a fallback.");
        }

        [Test]
        public void StartedDate_StaysEmpty_WhenAToDoItemHasNoStartDate()
        {
            var created = new DateTime(2026, 5, 4, 9, 0, 0, DateTimeKind.Utc);
            var workItem = AnItem(StateCategories.ToDo, created, startedDate: null);

            var dto = new WorkItemDto(workItem, TestToday.Clock, isBlocked: false);

            Assert.That(dto.StartedDate, Is.Null,
                "An item that has not started must not be shown as started.");
        }

        private static WorkItem AnItem(StateCategories category, DateTime created, DateTime? startedDate)
        {
            return new WorkItem
            {
                Name = "Item",
                ReferenceId = "PHX-5",
                State = category == StateCategories.Doing ? "In Progress" : "New",
                StateCategory = category,
                CreatedDate = created,
                StartedDate = startedDate,
            };
        }
    }
}
