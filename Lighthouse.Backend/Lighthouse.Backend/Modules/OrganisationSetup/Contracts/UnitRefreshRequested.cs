using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>Somebody asked for these units to be fetched again; asked for together, they are announced together.</summary>
    public sealed record UnitRefreshRequested(params IReadOnlyCollection<UnitId> Units) : IDomainEvent;
}
