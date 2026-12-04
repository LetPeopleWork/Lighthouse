using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Adapters.Persistence
{
    /// <summary>
    /// Mutation-driven characterization tests for BlockedCountSnapshotRepository.GetLatestAtOrBefore
    /// (Bug 5522 seed lookup). The builder and controller tests mock the repository, so the
    /// OrderByDescending / predicate mutations Stryker survived are pinned here against a database built the way the host's is.
    /// </summary>
    public class BlockedCountSnapshotRepositoryTests : RepositoryAdapterFixture
    {
        [Test]
        public async Task GetLatestAtOrBefore_ReturnsTheLatestSnapshotAtOrBeforeTheCutoff()
        {
            // Kills Stryker mutant 8437 (OrderByDescending() -> OrderBy()): earliest-first ordering
            // would return the 2026-06-30 row (count 1) instead of the 2026-07-09 row (count 3).
            // The 2026-07-10 row is after the cutoff and must never be returned (<= date pin).
            var cutoff = new DateOnly(2026, 7, 9);
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 6, 30), 1);
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 5), 2);
            await GivenSnapshot(1, OwnerType.Team, cutoff, 3);
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 10), 4);

            var subject = CreateSubject();
            var latest = subject.GetLatestAtOrBefore(1, OwnerType.Team, cutoff);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(latest, Is.Not.Null);
                Assert.That(latest!.RecordedAt, Is.EqualTo(cutoff),
                    "a snapshot exactly on the cutoff is included (<= date) and is the latest at-or-before");
                Assert.That(latest.BlockedCount, Is.EqualTo(3));
            }
        }

        [Test]
        public async Task GetLatestAtOrBefore_NeverReturnsSnapshotsOfOtherOwnersOrTypes()
        {
            // Kills Stryker mutant 8439 (&& -> ||): a ||-mutated predicate would match the
            // wrong-owner rows on 2026-07-09 and return one of them instead of the 2026-07-01 row.
            var cutoff = new DateOnly(2026, 7, 9);
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 1), 3);
            await GivenSnapshot(2, OwnerType.Team, cutoff, 70);
            await GivenSnapshot(1, OwnerType.Portfolio, cutoff, 80);

            var subject = CreateSubject();
            var latest = subject.GetLatestAtOrBefore(1, OwnerType.Team, cutoff);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(latest, Is.Not.Null);
                Assert.That(latest!.OwnerId, Is.EqualTo(1));
                Assert.That(latest.OwnerType, Is.EqualTo(OwnerType.Team));
                Assert.That(latest.RecordedAt, Is.EqualTo(new DateOnly(2026, 7, 1)));
                Assert.That(latest.BlockedCount, Is.EqualTo(3));
            }
        }

        [Test]
        public async Task GetLatestAtOrBefore_OnlyOtherOwnersOrTypesExist_ReturnsNull()
        {
            // Second pin for mutant 8439: with no matching owner row at all, a ||-mutated predicate
            // would still find the wrong-owner rows and fabricate a seed where none exists.
            var cutoff = new DateOnly(2026, 7, 9);
            await GivenSnapshot(2, OwnerType.Team, new DateOnly(2026, 7, 1), 7);
            await GivenSnapshot(1, OwnerType.Portfolio, new DateOnly(2026, 7, 8), 8);

            var subject = CreateSubject();
            var latest = subject.GetLatestAtOrBefore(1, OwnerType.Team, cutoff);

            Assert.That(latest, Is.Null,
                "snapshots of a different OwnerId or OwnerType must never seed the series");
        }

        [Test]
        public async Task GetOnDate_ReturnsTheSnapshotOfThatOwnerOnExactlyThatDay()
        {
            var day = new DateOnly(2026, 7, 9);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(-1), 1);
            await GivenSnapshot(1, OwnerType.Team, day, 2);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(1), 3);
            await GivenSnapshot(2, OwnerType.Team, day, 40);
            await GivenSnapshot(1, OwnerType.Portfolio, day, 50);

            var found = CreateSubject().GetOnDate(1, OwnerType.Team, day);

            Assert.That(found, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(found.BlockedCount, Is.EqualTo(2));
                Assert.That(found.OwnerId, Is.EqualTo(1));
                Assert.That(found.OwnerType, Is.EqualTo(OwnerType.Team));
                Assert.That(found.RecordedAt, Is.EqualTo(day));
            }
        }

        [Test]
        public async Task GetOnDate_NothingWasTakenOnThatDay_ReturnsNull()
        {
            var day = new DateOnly(2026, 7, 9);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(-1), 1);
            await GivenSnapshot(2, OwnerType.Team, day, 40);
            await GivenSnapshot(1, OwnerType.Portfolio, day, 50);

            Assert.That(CreateSubject().GetOnDate(1, OwnerType.Team, day), Is.Null);
        }

        [Test]
        public async Task A_second_snapshot_of_one_owner_on_one_day_is_refused_by_the_database()
        {
            var day = new DateOnly(2026, 7, 9);
            await GivenSnapshot(1, OwnerType.Team, day, 1);

            await Assert.ThatAsync(() => GivenSnapshot(1, OwnerType.Team, day, 2), Throws.TypeOf<DbUpdateException>());
        }

        [Test]
        public async Task GetBetween_ReadsOneOwnersDaysFromStartToEndInclusive_OldestDayFirst_WhateverTheInsertOrder()
        {
            var random = new Random(6375);
            var seeded = new List<(int OwnerId, OwnerType OwnerType, DateOnly Day, int Count)>();
            foreach (var owner in new[] { (1, OwnerType.Team), (2, OwnerType.Team), (1, OwnerType.Portfolio) })
            {
                foreach (var offset in Enumerable.Range(0, 10))
                {
                    seeded.Add((owner.Item1, owner.Item2, new DateOnly(2026, 7, 1).AddDays(offset), random.Next(0, 50)));
                }
            }

            foreach (var row in seeded.OrderBy(_ => random.Next()))
            {
                await GivenSnapshot(row.OwnerId, row.OwnerType, row.Day, row.Count);
            }

            var start = new DateOnly(2026, 7, 3);
            var end = new DateOnly(2026, 7, 7);
            var expected = seeded
                .Where(row => row.OwnerId == 1 && row.OwnerType == OwnerType.Team && row.Day >= start && row.Day <= end)
                .OrderBy(row => row.Day)
                .Select(row => (row.Day, row.Count))
                .ToList();

            var read = CreateSubject().GetBetween(1, OwnerType.Team, start, end);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(expected, Has.Count.EqualTo(5), "The window must hold both bounds and the days between them.");
                Assert.That(read.Select(snapshot => (snapshot.RecordedAt, snapshot.BlockedCount)), Is.EqualTo(expected));
                Assert.That(read.Select(snapshot => (snapshot.OwnerId, snapshot.OwnerType)), Has.All.EqualTo((1, OwnerType.Team)));
            }
        }

        [Test]
        public async Task GetBetween_NothingFallsInTheWindow_ReadsAnEmptyList()
        {
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 2), 1);
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 8), 2);
            await GivenSnapshot(2, OwnerType.Team, new DateOnly(2026, 7, 5), 3);

            var read = CreateSubject().GetBetween(1, OwnerType.Team, new DateOnly(2026, 7, 3), new DateOnly(2026, 7, 7));

            Assert.That(read, Is.Empty);
        }

        [Test]
        public async Task HasSnapshotBefore_TwoSnapshotsOfTheOwnerBeforeTheDay_AnswersTrueWithoutThrowing()
        {
            var day = new DateOnly(2026, 7, 9);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(-2), 1);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(-1), 2);

            Assert.That(CreateSubject().HasSnapshotBefore(1, OwnerType.Team, day), Is.True);
        }

        [Test]
        public async Task HasSnapshotBefore_ExactlyOneSnapshotOfTheOwnerBeforeTheDay_AnswersTrue()
        {
            var day = new DateOnly(2026, 7, 9);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(-3), 1);
            await GivenSnapshot(1, OwnerType.Team, day, 2);
            await GivenSnapshot(2, OwnerType.Team, day.AddDays(-1), 3);

            Assert.That(CreateSubject().HasSnapshotBefore(1, OwnerType.Team, day), Is.True);
        }

        [Test]
        public async Task HasSnapshotBefore_OnlyTheDayItselfLaterDaysOtherOwnersOrTypesExist_AnswersFalse()
        {
            var day = new DateOnly(2026, 7, 9);
            await GivenSnapshot(1, OwnerType.Team, day, 1);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(1), 2);
            await GivenSnapshot(2, OwnerType.Team, day.AddDays(-1), 3);
            await GivenSnapshot(1, OwnerType.Portfolio, day.AddDays(-1), 4);

            Assert.That(CreateSubject().HasSnapshotBefore(1, OwnerType.Team, day), Is.False);
        }

        private BlockedCountSnapshotRepository CreateSubject()
        {
            return new BlockedCountSnapshotRepository(AFreshContext(), Mock.Of<ILogger<BlockedCountSnapshotRepository>>());
        }

        private async Task GivenSnapshot(
            int ownerId, OwnerType ownerType, DateOnly recordedAt, int blockedCount)
        {
            DatabaseContext.BlockedCountSnapshots.Add(new BlockedCountSnapshot
            {
                OwnerId = ownerId,
                OwnerType = ownerType,
                RecordedAt = recordedAt,
                BlockedCount = blockedCount,
            });
            await DatabaseContext.SaveChangesAsync();
        }
    }
}
