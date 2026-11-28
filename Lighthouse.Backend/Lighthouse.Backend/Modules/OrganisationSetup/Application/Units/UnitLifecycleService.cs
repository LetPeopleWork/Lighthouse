using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    public sealed class UnitLifecycleService(
        IRepository<Team> teamRepository,
        IPortfolioRepository portfolioRepository,
        IUpdateQueueService updateQueueService) : IUnitLifecycle
    {
        public async Task<UnitSaveOutcome> CreateTeam(Team team, CancellationToken cancellationToken)
        {
            teamRepository.Add(team);
            await teamRepository.Save();

            return new UnitSaveOutcome.UnitSaved(UnitId.ForTeam(team.Id));
        }

        public async Task<UnitSaveOutcome> CreatePortfolio(Portfolio portfolio, CancellationToken cancellationToken)
        {
            portfolioRepository.Add(portfolio);
            await portfolioRepository.Save();

            return new UnitSaveOutcome.UnitSaved(UnitId.ForPortfolio(portfolio.Id));
        }

        public Task<DeletionOutcome> Delete(UnitId unit, CancellationToken cancellationToken)
        {
            if (unit == UnitId.ForTeam(unit.Number))
            {
                return DeleteTeam(unit.Number, cancellationToken);
            }

            if (unit == UnitId.ForPortfolio(unit.Number))
            {
                return DeletePortfolio(unit.Number, cancellationToken);
            }

            return Task.FromResult<DeletionOutcome>(new DeletionOutcome.UnitNotFound(unit));
        }

        private async Task<DeletionOutcome> DeleteTeam(int teamId, CancellationToken cancellationToken)
        {
            var workedPortfolioIds = portfolioRepository.GetPortfolioIdsForTeam(teamId);

            var owningPortfolioIds = portfolioRepository.GetAll()
                .Where(p => p.OwningTeamId == teamId)
                .Select(p => p.Id)
                .ToList();

            IReadOnlyList<int> allAffectedIds = workedPortfolioIds.Union(owningPortfolioIds).Distinct().ToList();

            await updateQueueService.EnqueueAndAwaitAsync(
                UpdateType.TeamDelete,
                teamId,
                async serviceProvider =>
                {
                    var teams = serviceProvider.GetRequiredService<IRepository<Team>>();
                    teams.Remove(teamId);
                    await teams.Save();

                    var dispatcher = serviceProvider.GetRequiredService<IDomainEventDispatcher>();
                    await dispatcher.PublishAsync(new TeamDeleted(teamId, allAffectedIds), cancellationToken);
                },
                cancellationToken);

            return new DeletionOutcome.Deleted(UnitId.ForTeam(teamId), [.. allAffectedIds.Select(UnitId.ForPortfolio)]);
        }

        private async Task<DeletionOutcome> DeletePortfolio(int portfolioId, CancellationToken cancellationToken)
        {
            if (!portfolioRepository.Exists(portfolioId))
            {
                return new DeletionOutcome.UnitNotFound(UnitId.ForPortfolio(portfolioId));
            }

            await updateQueueService.EnqueueAndAwaitAsync(
                UpdateType.PortfolioDelete,
                portfolioId,
                async serviceProvider =>
                {
                    var portfolios = serviceProvider.GetRequiredService<IRepository<Portfolio>>();
                    portfolios.Remove(portfolioId);
                    await portfolios.Save();

                    var dispatcher = serviceProvider.GetRequiredService<IDomainEventDispatcher>();
                    await dispatcher.PublishAsync(new PortfolioDeleted(portfolioId), cancellationToken);
                },
                cancellationToken);

            return new DeletionOutcome.Deleted(UnitId.ForPortfolio(portfolioId), []);
        }
    }
}
