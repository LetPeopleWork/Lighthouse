using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public class RecurringBlackoutRuleService(IRecurringBlackoutRuleStore repository, IDomainEventDispatcher domainEventDispatcher, SetUpLicence licence) : IRecurringBlackoutRuleService
    {
        private readonly IRecurringBlackoutRuleStore repository = repository ?? throw new ArgumentNullException(nameof(repository));

        private readonly IDomainEventDispatcher domainEventDispatcher = domainEventDispatcher ?? throw new ArgumentNullException(nameof(domainEventDispatcher));

        private readonly SetUpLicence licence = licence ?? throw new ArgumentNullException(nameof(licence));

        public IEnumerable<RecurringBlackoutRuleDto> GetAll()
        {
            return repository.GetAll()
                .OrderBy(rule => rule.Start)
                .ThenBy(rule => rule.Id)
                .Select(rule => new RecurringBlackoutRuleDto(rule));
        }

        public async Task<CalendarWriteOutcome<RecurringBlackoutRuleDto>> Create(RecurringBlackoutRuleDto dto)
        {
            if (!licence.CoversPremiumChanges())
            {
                return new CalendarWriteOutcome<RecurringBlackoutRuleDto>.NotPremium();
            }

            RecurringBlackoutRule entry;
            try
            {
                entry = dto.ToEntity();
            }
            catch (ArgumentException refused)
            {
                return new CalendarWriteOutcome<RecurringBlackoutRuleDto>.NotAccepted(refused.Message);
            }

            repository.Add(entry);
            await repository.Save();

            await domainEventDispatcher.PublishAsync(new BlackoutConfigurationChanged());

            return new CalendarWriteOutcome<RecurringBlackoutRuleDto>.Written(new RecurringBlackoutRuleDto(entry));
        }

        public async Task<CalendarWriteOutcome<RecurringBlackoutRuleDto>> Update(int id, RecurringBlackoutRuleDto dto)
        {
            if (!licence.CoversPremiumChanges())
            {
                return new CalendarWriteOutcome<RecurringBlackoutRuleDto>.NotPremium();
            }

            RecurringBlackoutRule replacement;
            try
            {
                replacement = dto.ToEntity();
            }
            catch (ArgumentException refused)
            {
                return new CalendarWriteOutcome<RecurringBlackoutRuleDto>.NotAccepted(refused.Message);
            }

            var existing = repository.FindById(id);
            if (existing is null)
            {
                return new CalendarWriteOutcome<RecurringBlackoutRuleDto>.NotFound($"Recurring blackout rule with id {id} not found.");
            }

            existing.Become(replacement);

            await repository.Save();

            await domainEventDispatcher.PublishAsync(new BlackoutConfigurationChanged());

            return new CalendarWriteOutcome<RecurringBlackoutRuleDto>.Written(new RecurringBlackoutRuleDto(existing));
        }

        public async Task<CalendarWriteOutcome<int>> Delete(int id)
        {
            if (!licence.CoversPremiumChanges())
            {
                return new CalendarWriteOutcome<int>.NotPremium();
            }

            if (!repository.Exists(id))
            {
                return new CalendarWriteOutcome<int>.NotFound($"Recurring blackout rule with id {id} not found.");
            }

            repository.Remove(id);
            await repository.Save();

            await domainEventDispatcher.PublishAsync(new BlackoutConfigurationChanged());

            return new CalendarWriteOutcome<int>.Written(id);
        }
    }
}
