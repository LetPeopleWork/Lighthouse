using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>
    /// Creates and deletes the units of both levels and is the only place that announces it. Each announcement goes
    /// out once the change is saved, so a reaction that reads the store sees what was stored.
    /// </summary>
    public sealed class UnitLifecycleService(
        IRepository<Team> teamRepository,
        IPortfolioRepository portfolioRepository,
        IUpdateQueueService updateQueueService,
        IDomainEventDispatcher domainEventDispatcher) : IUnitLifecycle
    {
        public async Task<UnitSaveOutcome> CreateTeam(Team team, CancellationToken cancellationToken)
        {
            teamRepository.Add(team);
            await teamRepository.Save();

            return await Announced(UnitId.ForTeam(team.Id), cancellationToken);
        }

        public async Task<UnitSaveOutcome> CreatePortfolio(Portfolio portfolio, CancellationToken cancellationToken)
        {
            portfolioRepository.Add(portfolio);
            await portfolioRepository.Save();

            return await Announced(UnitId.ForPortfolio(portfolio.Id), cancellationToken);
        }

        public Task<DeletionOutcome> Delete(UnitId unit, CancellationToken cancellationToken)
        {
            if (unit == UnitId.ForTeam(unit.Number))
            {
                return DeleteTeam(unit, cancellationToken);
            }

            if (unit == UnitId.ForPortfolio(unit.Number))
            {
                return DeletePortfolio(unit, cancellationToken);
            }

            return Task.FromResult<DeletionOutcome>(new DeletionOutcome.UnitNotFound(unit));
        }

        private async Task<UnitSaveOutcome> Announced(UnitId unit, CancellationToken cancellationToken)
        {
            await domainEventDispatcher.PublishAsync(new UnitCreated(unit), cancellationToken);

            return new UnitSaveOutcome.UnitSaved(unit);
        }

        private Task<DeletionOutcome> DeleteTeam(UnitId team, CancellationToken cancellationToken)
        {
            var workedPortfolioIds = portfolioRepository.GetPortfolioIdsForTeam(team.Number);

            var owningPortfolioIds = portfolioRepository.GetAll()
                .Where(p => p.OwningTeamId == team.Number)
                .Select(p => p.Id);

            IReadOnlyList<UnitId> portfoliosThatReferencedIt = [.. workedPortfolioIds.Union(owningPortfolioIds).Select(UnitId.ForPortfolio)];

            return DeleteQueued(UpdateType.TeamDelete, new UnitDeleted(team, portfoliosThatReferencedIt), RemoveAndSave<Team>, cancellationToken);
        }

        private Task<DeletionOutcome> DeletePortfolio(UnitId portfolio, CancellationToken cancellationToken)
        {
            if (!portfolioRepository.Exists(portfolio.Number))
            {
                return Task.FromResult<DeletionOutcome>(new DeletionOutcome.UnitNotFound(portfolio));
            }

            return DeleteQueued(UpdateType.PortfolioDelete, new UnitDeleted(portfolio, []), RemoveAndSave<Portfolio>, cancellationToken);
        }

        private async Task<DeletionOutcome> DeleteQueued(
            UpdateType updateType,
            UnitDeleted deletion,
            Func<IServiceProvider, int, Task> removeAndSave,
            CancellationToken cancellationToken)
        {
            await updateQueueService.EnqueueAndAwaitAsync(
                updateType,
                deletion.Unit.Number,
                async serviceProvider =>
                {
                    await removeAndSave(serviceProvider, deletion.Unit.Number);

                    var dispatcher = serviceProvider.GetRequiredService<IDomainEventDispatcher>();
                    await dispatcher.PublishAsync(deletion, cancellationToken);
                },
                cancellationToken);

            return new DeletionOutcome.Deleted(deletion.Unit, deletion.UnitsThatReferencedIt);
        }

        private static async Task RemoveAndSave<TUnit>(IServiceProvider serviceProvider, int id) where TUnit : class
        {
            var units = serviceProvider.GetRequiredService<IRepository<TUnit>>();
            units.Remove(id);
            await units.Save();
        }
    }
}
