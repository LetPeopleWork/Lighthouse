using Lighthouse.Backend.Models.Events;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <param name="Level">The stored level key, such as Portfolio.</param>
    public sealed record LevelRemoved(string Level) : IDomainEvent;
}
