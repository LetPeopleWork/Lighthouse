using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public class BlackoutPeriodService(IBlackoutPeriodStore repository, IRecurringBlackoutRuleStore recurringRuleRepository, IDomainEventDispatcher domainEventDispatcher, SetUpLicence licence) : IBlackoutPeriodService
    {
        private readonly IBlackoutPeriodStore repository = repository ?? throw new ArgumentNullException(nameof(repository));

        private readonly IRecurringBlackoutRuleStore recurringRuleRepository = recurringRuleRepository ?? throw new ArgumentNullException(nameof(recurringRuleRepository));

        private readonly IDomainEventDispatcher domainEventDispatcher = domainEventDispatcher ?? throw new ArgumentNullException(nameof(domainEventDispatcher));

        private readonly SetUpLicence licence = licence ?? throw new ArgumentNullException(nameof(licence));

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

        public async Task<CalendarWriteOutcome<BlackoutPeriod>> Create(BlackoutPeriodDto dto)
        {
            if (!licence.CoversPremiumChanges())
            {
                return new CalendarWriteOutcome<BlackoutPeriod>.NotPremium();
            }

            BlackoutPeriod entry;
            try
            {
                entry = new BlackoutPeriod(dto.Start, dto.End, dto.Description);
            }
            catch (ArgumentException refused)
            {
                return new CalendarWriteOutcome<BlackoutPeriod>.NotAccepted(refused.Message);
            }

            repository.Add(entry);
            await repository.Save();

            await domainEventDispatcher.PublishAsync(new BlackoutConfigurationChanged());

            return new CalendarWriteOutcome<BlackoutPeriod>.Written(entry);
        }

        public async Task<CalendarWriteOutcome<BlackoutPeriod>> Update(int id, BlackoutPeriodDto dto)
        {
            if (!licence.CoversPremiumChanges())
            {
                return new CalendarWriteOutcome<BlackoutPeriod>.NotPremium();
            }

            BlackoutPeriod replacement;
            try
            {
                replacement = new BlackoutPeriod(dto.Start, dto.End, dto.Description);
            }
            catch (ArgumentException refused)
            {
                return new CalendarWriteOutcome<BlackoutPeriod>.NotAccepted(refused.Message);
            }

            var existing = repository.FindById(id);
            if (existing is null)
            {
                return new CalendarWriteOutcome<BlackoutPeriod>.NotFound($"Blackout period with id {id} not found.");
            }

            existing.Become(replacement);

            await repository.Save();

            await domainEventDispatcher.PublishAsync(new BlackoutConfigurationChanged());

            return new CalendarWriteOutcome<BlackoutPeriod>.Written(existing);
        }

        public async Task<CalendarWriteOutcome<int>> Delete(int id)
        {
            if (!licence.CoversPremiumChanges())
            {
                return new CalendarWriteOutcome<int>.NotPremium();
            }

            if (!repository.Exists(id))
            {
                return new CalendarWriteOutcome<int>.NotFound($"Blackout period with id {id} not found.");
            }

            repository.Remove(id);
            await repository.Save();

            await domainEventDispatcher.PublishAsync(new BlackoutConfigurationChanged());

            return new CalendarWriteOutcome<int>.Written(id);
        }
    }
}
