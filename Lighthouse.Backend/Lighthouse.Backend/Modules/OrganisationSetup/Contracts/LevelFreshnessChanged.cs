using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <param name="Level">The stored level key, such as Team or Portfolio.</param>
    public sealed record LevelFreshnessChanged(LevelId Level) : IDomainEvent;
}
