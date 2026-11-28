using Lighthouse.Backend.Models.Events;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    public sealed record UnitCreated(UnitId Unit) : IDomainEvent;
}
