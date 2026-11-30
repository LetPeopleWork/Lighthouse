using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Policies
{
    /// <summary>A lowered value would otherwise wait for the next check, by which time a unit's data may be older than it.</summary>
    public sealed class LevelFreshnessChangedWakeUpHandler(IRefreshLoopWakeUp wakeUp, ILogger<LevelFreshnessChangedWakeUpHandler> logger)
        : IDomainEventHandler<LevelFreshnessChanged>
    {
        public Task HandleAsync(LevelFreshnessChanged domainEvent, CancellationToken cancellationToken)
        {
            logger.LogInformation("The freshness value of level {Level} changed: checking every unit now", domainEvent.Level);
            wakeUp.Release();
            return Task.CompletedTask;
        }
    }
}
