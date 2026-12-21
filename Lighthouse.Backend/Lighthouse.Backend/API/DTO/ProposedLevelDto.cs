using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.API.DTO
{
    /// <param name="Level">The number of the level: 1 for the Teams, 2 for the level above.</param>
    /// <param name="Types">The types a new connection of the tracker starts with on the level, possibly none.</param>
    public sealed record ProposedLevelDto(int Level, IReadOnlyList<string> Types)
    {
        public static ProposedLevelDto From(ProposedLevel level) => new(level.Level.ToNumber(), level.Types);
    }
}
