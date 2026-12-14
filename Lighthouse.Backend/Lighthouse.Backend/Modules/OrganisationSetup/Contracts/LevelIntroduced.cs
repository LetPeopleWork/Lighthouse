using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <param name="Level">The level that was added.</param>
    /// <param name="RightAboveTheLeaf">The level right above the Teams once the level was added.</param>
    public sealed record LevelIntroduced(LevelId Level, LevelId RightAboveTheLeaf) : IDomainEvent;
}
