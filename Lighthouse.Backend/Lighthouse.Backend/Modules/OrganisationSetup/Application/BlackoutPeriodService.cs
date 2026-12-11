using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public class BlackoutPeriodService(IBlackoutPeriodStore repository, IRecurringBlackoutRuleStore recurringRuleRepository, IDomainEventDispatcher domainEventDispatcher) : IBlackoutPeriodService
    {
        private readonly IBlackoutPeriodStore repository = repository ?? throw new ArgumentNullException(nameof(repository));

        private readonly IRecurringBlackoutRuleStore recurringRuleRepository = recurringRuleRepository ?? throw new ArgumentNullException(nameof(recurringRuleRepository));

        private readonly IDomainEventDispatcher domainEventDispatcher = domainEventDispatcher ?? throw new ArgumentNullException(nameof(domainEventDispatcher));

        public IEnumerable<BlackoutPeriod> GetAll()
        {
            return repository.GetAll()
                .OrderBy(bp => bp.Start)
                .ThenBy(bp => bp.End);
        }

        public IReadOnlyList<BlackoutPeriod> GetEffectiveBlackoutDays(DateTime windowStart, DateTime windowEnd)
        {
            var oneOffPeriods = repository.GetAll();

            var windowStartDay = DateOnly.FromDateTime(windowStart);
            var windowEndDay = DateOnly.FromDateTime(windowEnd);

            var materializedRecurringDays = recurringRuleRepository.GetAll()
                .SelectMany(rule => rule.ExpandToBlackoutDays(windowStartDay, windowEndDay));

            return oneOffPeriods.Concat(materializedRecurringDays).ToList();
        }

        public BlackoutPeriod? GetById(int id)
        {
            return repository.FindById(id);
        }

        public async Task<BlackoutPeriod> Create(BlackoutPeriodDto dto)
        {
            var blackoutPeriod = new BlackoutPeriod(dto.Start, dto.End, dto.Description);

            repository.Add(blackoutPeriod);
            await repository.Save();

            await domainEventDispatcher.PublishAsync(new BlackoutConfigurationChanged());

            return blackoutPeriod;
        }

        public async Task<BlackoutPeriod> Update(int id, BlackoutPeriodDto dto)
        {
            var replacement = new BlackoutPeriod(dto.Start, dto.End, dto.Description);

            var existing = repository.FindById(id)
                ?? throw new KeyNotFoundException($"Blackout period with id {id} not found.");

            existing.Become(replacement);

            await repository.Save();

            await domainEventDispatcher.PublishAsync(new BlackoutConfigurationChanged());

            return existing;
        }

        public async Task Delete(int id)
        {
            if (!repository.Exists(id))
            {
                throw new KeyNotFoundException($"Blackout period with id {id} not found.");
            }

            repository.Remove(id);
            await repository.Save();

            await domainEventDispatcher.PublishAsync(new BlackoutConfigurationChanged());
        }
    }
}
