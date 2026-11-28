using Lighthouse.Backend.Models.Events;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    public sealed record UnitDeleted(UnitId Unit, IReadOnlyList<UnitId> UnitsThatReferencedIt) : IDomainEvent;
}
