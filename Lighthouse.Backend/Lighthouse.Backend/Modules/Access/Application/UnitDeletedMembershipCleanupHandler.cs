using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.Access.Application
{
    /// <summary>The people, groups and API keys of a deleted Team or Portfolio leave with it.</summary>
    public class UnitDeletedMembershipCleanupHandler(
        IRbacAdministrationService rbacAdministrationService,
        ILogger<UnitDeletedMembershipCleanupHandler> logger) : IDomainEventHandler<UnitDeleted>
    {
        public async Task HandleAsync(UnitDeleted domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);

            var unit = domainEvent.Unit;
            if (unit == UnitId.ForTeam(unit.Number))
            {
                await RemoveAssignmentsOn(PermissionScopeType.Team, unit.Number, cancellationToken);
            }

            if (unit == UnitId.ForPortfolio(unit.Number))
            {
                await RemoveAssignmentsOn(PermissionScopeType.Portfolio, unit.Number, cancellationToken);
            }
        }

        private async Task RemoveAssignmentsOn(PermissionScopeType scopeType, int scopeId, CancellationToken cancellationToken)
        {
            var result = await rbacAdministrationService.RemoveUnitAssignmentsAsync(scopeType, scopeId, cancellationToken);

            if (!result.Succeeded)
            {
                logger.LogError(
                    "The access rows of deleted {ScopeType} {ScopeId} were not removed ({ErrorCode}): {Message}",
                    scopeType, scopeId, result.ErrorCode, result.Message);
            }
        }
    }
}
