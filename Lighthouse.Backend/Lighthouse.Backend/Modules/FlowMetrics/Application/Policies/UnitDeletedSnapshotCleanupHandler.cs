using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    /// <summary>
    /// The four snapshot tables key their rows by owner with no foreign key, so a deleted Team or Portfolio would leave
    /// them behind. Every removal is idempotent, so a run that stopped half way converges when it runs again.
    /// </summary>
    public class UnitDeletedSnapshotCleanupHandler(
        IBlockedCountSnapshotRepository blockedCountSnapshots,
        IPercentilesOverTimeSnapshotRepository percentilesSnapshots,
        IProcessBehaviorSnapshotRepository processBehaviorSnapshots,
        IWithinSleSnapshotRepository withinSleSnapshots) : IDomainEventHandler<UnitDeleted>
    {
        public async Task HandleAsync(UnitDeleted domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);

            var unit = domainEvent.Unit;
            if (unit == UnitId.ForTeam(unit.Number))
            {
                await RemoveSnapshotsOf(OwnerType.Team, unit.Number);
            }

            if (unit == UnitId.ForPortfolio(unit.Number))
            {
                await RemoveSnapshotsOf(OwnerType.Portfolio, unit.Number);
            }
        }

        private async Task RemoveSnapshotsOf(OwnerType ownerType, int ownerId)
        {
            await RemoveAll(blockedCountSnapshots, blockedCountSnapshots.GetAllByPredicate(row => row.OwnerId == ownerId && row.OwnerType == ownerType));
            await RemoveAll(percentilesSnapshots, percentilesSnapshots.GetAllByPredicate(row => row.OwnerId == ownerId && row.OwnerType == ownerType));
            await RemoveAll(processBehaviorSnapshots, processBehaviorSnapshots.GetAllByPredicate(row => row.OwnerId == ownerId && row.OwnerType == ownerType));
            await RemoveAll(withinSleSnapshots, withinSleSnapshots.GetAllByPredicate(row => row.OwnerId == ownerId && row.OwnerType == ownerType));
        }

        private static async Task RemoveAll<TSnapshot>(IRepository<TSnapshot> repository, IQueryable<TSnapshot> rows) where TSnapshot : class
        {
            foreach (var row in rows.ToList())
            {
                repository.Remove(row);
            }

            await repository.Save();
        }
    }
}
