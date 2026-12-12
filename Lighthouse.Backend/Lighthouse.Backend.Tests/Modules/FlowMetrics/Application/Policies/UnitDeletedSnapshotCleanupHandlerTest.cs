using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application.Policies
{
    [TestFixture]
    public class UnitDeletedSnapshotCleanupHandlerTest
    {
        private static readonly DateOnly Day = new(2026, 11, 27);

        private DbContextOptions<LighthouseAppContext> options = null!;

        [SetUp]
        public void GiveEachTestItsOwnDatabase()
        {
            options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
        }

        [Test]
        public async Task DeletingTeam3_RemovesItsRowsInAllFourTables_AndKeepsPortfolio3AndTeam4()
        {
            GivenSnapshotsOf((OwnerType.Team, 3), (OwnerType.Portfolio, 3), (OwnerType.Team, 4));

            await WhenDeleted(UnitId.ForTeam(3));

            Assert.That(SnapshotsKept(), Is.EqualTo(EveryTableOf((OwnerType.Portfolio, 3), (OwnerType.Team, 4))));
        }

        [Test]
        public async Task DeletingPortfolio3_RemovesItsRowsInAllFourTables_AndKeepsTeam3()
        {
            GivenSnapshotsOf((OwnerType.Team, 3), (OwnerType.Portfolio, 3));

            await WhenDeleted(UnitId.ForPortfolio(3));

            Assert.That(SnapshotsKept(), Is.EqualTo(EveryTableOf((OwnerType.Team, 3))));
        }

        [Test]
        public async Task DeletingTheSameUnitTwice_ChangesNothingTheSecondTime()
        {
            GivenSnapshotsOf((OwnerType.Team, 3), (OwnerType.Portfolio, 3));
            await WhenDeleted(UnitId.ForTeam(3));

            await WhenDeleted(UnitId.ForTeam(3));

            Assert.That(SnapshotsKept(), Is.EqualTo(EveryTableOf((OwnerType.Portfolio, 3))));
        }

        [Test]
        public async Task AUnitOnAnotherLevel_RemovesNothing()
        {
            GivenSnapshotsOf((OwnerType.Team, 3), (OwnerType.Portfolio, 3));

            await WhenDeleted(new UnitId(new LevelId(3), 3));

            Assert.That(SnapshotsKept(), Is.EqualTo(EveryTableOf((OwnerType.Team, 3), (OwnerType.Portfolio, 3))));
        }

        private void GivenSnapshotsOf(params (OwnerType Type, int Id)[] owners)
        {
            using var context = AContext();
            foreach (var (type, id) in owners)
            {
                context.BlockedCountSnapshots.Add(new BlockedCountSnapshot { OwnerId = id, OwnerType = type, RecordedAt = Day, BlockedCount = 2 });
                context.Set<PercentilesOverTimeSnapshot>().Add(new PercentilesOverTimeSnapshot { OwnerId = id, OwnerType = type, RecordedAt = Day, Horizon = PercentilesOverTimeSnapshot.NoHorizon });
                context.Set<ProcessBehaviorSnapshot>().Add(new ProcessBehaviorSnapshot { OwnerId = id, OwnerType = type, RecordedAt = Day, Unpl = 9, Average = 5, Lnpl = 1 });
                context.Set<WithinSleSnapshot>().Add(new WithinSleSnapshot { OwnerId = id, OwnerType = type, RecordedAt = Day, Horizon = 30, ClosedCount = 4, WithinCount = 3, SlePercentile = 85, SleDays = 10 });
            }

            context.SaveChanges();
        }

        private async Task WhenDeleted(UnitId unit)
        {
            using var context = AContext();
            var subject = new UnitDeletedSnapshotCleanupHandler(
                new BlockedCountSnapshotRepository(context, NullLogger<BlockedCountSnapshotRepository>.Instance),
                new PercentilesOverTimeSnapshotRepository(context, NullLogger<PercentilesOverTimeSnapshotRepository>.Instance),
                new ProcessBehaviorSnapshotRepository(context, NullLogger<ProcessBehaviorSnapshotRepository>.Instance),
                new WithinSleSnapshotRepository(context, NullLogger<WithinSleSnapshotRepository>.Instance));

            await subject.HandleAsync(new UnitDeleted(unit, []), CancellationToken.None);
        }

        private List<string> SnapshotsKept()
        {
            using var context = AContext();
            return
            [
                .. context.BlockedCountSnapshots.AsNoTracking().ToList().Select(row => $"blocked count of {row.OwnerType} {row.OwnerId}"),
                .. context.Set<PercentilesOverTimeSnapshot>().AsNoTracking().ToList().Select(row => $"percentiles of {row.OwnerType} {row.OwnerId}"),
                .. context.Set<ProcessBehaviorSnapshot>().AsNoTracking().ToList().Select(row => $"process behaviour of {row.OwnerType} {row.OwnerId}"),
                .. context.Set<WithinSleSnapshot>().AsNoTracking().ToList().Select(row => $"within SLE of {row.OwnerType} {row.OwnerId}"),
            ];
        }

        private static List<string> EveryTableOf(params (OwnerType Type, int Id)[] owners)
        {
            return
            [
                .. owners.Select(owner => $"blocked count of {owner.Type} {owner.Id}"),
                .. owners.Select(owner => $"percentiles of {owner.Type} {owner.Id}"),
                .. owners.Select(owner => $"process behaviour of {owner.Type} {owner.Id}"),
                .. owners.Select(owner => $"within SLE of {owner.Type} {owner.Id}"),
            ];
        }

        private LighthouseAppContext AContext()
            => new(options, new Mock<ICryptoService>().Object, NullLogger<LighthouseAppContext>.Instance);
    }
}
