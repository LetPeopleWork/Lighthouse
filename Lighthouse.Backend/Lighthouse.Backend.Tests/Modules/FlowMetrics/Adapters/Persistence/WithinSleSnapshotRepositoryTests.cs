using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Adapters.Persistence
{
    public class WithinSleSnapshotRepositoryTests : RepositoryAdapterFixture
    {
        private static readonly DateOnly Day = new(2026, 7, 9);

        [Test]
        public async Task GetOnDate_ReadsTheRowOfThatOwnerHorizonAndDay_AndNoOtherRow()
        {
            await Given(1, OwnerType.Team, Day, 30, closedCount: 11);
            await Given(1, OwnerType.Team, Day.AddDays(-1), 30, closedCount: 90);
            await Given(1, OwnerType.Team, Day, 60, closedCount: 91);
            await Given(2, OwnerType.Team, Day, 30, closedCount: 92);
            await Given(1, OwnerType.Portfolio, Day, 30, closedCount: 93);

            var found = CreateSubject().GetOnDate(1, OwnerType.Team, 30, Day);

            Assert.That(found, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(found.ClosedCount, Is.EqualTo(11));
                Assert.That(found.RecordedAt, Is.EqualTo(Day));
                Assert.That(found.Horizon, Is.EqualTo(30));
            }
        }

        [Test]
        public async Task GetOnDate_NothingMatchesTheDay_ReadsNull()
        {
            await Given(1, OwnerType.Team, Day.AddDays(1), 30, closedCount: 1);
            await Given(1, OwnerType.Team, Day, 60, closedCount: 2);
            await Given(2, OwnerType.Team, Day, 30, closedCount: 3);

            Assert.That(CreateSubject().GetOnDate(1, OwnerType.Team, 30, Day), Is.Null);
        }

        private WithinSleSnapshotRepository CreateSubject()
        {
            return new WithinSleSnapshotRepository(AFreshContext(), Mock.Of<ILogger<WithinSleSnapshotRepository>>());
        }

        private async Task Given(int ownerId, OwnerType ownerType, DateOnly day, int horizon, int closedCount)
        {
            DatabaseContext.WithinSleSnapshots.Add(new WithinSleSnapshot
            {
                OwnerId = ownerId,
                OwnerType = ownerType,
                RecordedAt = day,
                Horizon = horizon,
                ClosedCount = closedCount,
                WithinCount = 0,
                SlePercentile = 85,
                SleDays = 10,
            });
            await DatabaseContext.SaveChangesAsync();
        }
    }
}
