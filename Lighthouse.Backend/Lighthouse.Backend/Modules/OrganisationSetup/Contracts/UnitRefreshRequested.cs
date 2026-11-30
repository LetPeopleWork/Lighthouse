using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    public sealed record UnitRefreshRequested(UnitId Unit) : IDomainEvent;
}
