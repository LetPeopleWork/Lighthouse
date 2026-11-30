using Lighthouse.Backend.Models.Events;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <param name="Level">The stored level key, such as Team or Portfolio.</param>
    public sealed record LevelFreshnessChanged(string Level) : IDomainEvent;
}
