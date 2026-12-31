using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class BackdatedBlockedSpells : IBackdatedBlockedSpells
    {
        private readonly IWorkItemBlockedTransitionRepository transitionRepository;
        private readonly IFeatureBlockedTransitionRepository featureTransitionRepository;

        public BackdatedBlockedSpells(
            IWorkItemBlockedTransitionRepository transitionRepository,
            IFeatureBlockedTransitionRepository featureTransitionRepository)
        {
            this.transitionRepository = transitionRepository;
            this.featureTransitionRepository = featureTransitionRepository;
        }

        public async Task RecordForTeam(IReadOnlyList<(int WorkItemId, DateTime EnteredAt)> spells)
        {
            foreach (var (workItemId, enteredAt) in spells)
            {
                if (transitionRepository.GetOpenSpells(workItemId) is [var existingOpen, ..])
                {
                    existingOpen.EnteredAt = enteredAt;
                    continue;
                }

                transitionRepository.Add(new WorkItemBlockedTransition
                {
                    WorkItemId = workItemId,
                    EnteredAt = enteredAt,
                    LeftAt = null,
                });
            }

            await transitionRepository.Save();
        }

        public async Task RecordForPortfolio(UnitId portfolio, IReadOnlyList<(int FeatureId, DateTime EnteredAt)> spells)
        {
            foreach (var (featureId, enteredAt) in spells)
            {
                if (featureTransitionRepository.GetOpenSpells(portfolio.Number, featureId) is [var existingOpen, ..])
                {
                    existingOpen.EnteredAt = enteredAt;
                    continue;
                }

                featureTransitionRepository.Add(new FeatureBlockedTransition
                {
                    FeatureId = featureId,
                    PortfolioId = portfolio.Number,
                    PortfolioLevelId = portfolio.Level.Id,
                    EnteredAt = enteredAt,
                    LeftAt = null,
                });
            }

            await featureTransitionRepository.Save();
        }
    }
}
