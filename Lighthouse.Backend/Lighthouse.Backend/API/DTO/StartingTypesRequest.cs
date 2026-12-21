using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// The lists an admin chose for a new connection, one entry per level. The fields are nullable so that a missing
    /// list reaches the mapping and is refused there with its own reason, rather than by the framework's validation.
    /// </summary>
    public sealed record StartingTypesRequest(IReadOnlyList<StartingTypesRequest.LevelEntry>? Levels)
    {
        public IReadOnlyList<LevelTypes> ToLevelTypes()
            => [.. (Levels ?? []).Select(entry => new LevelTypes(LevelId.FromNumber(entry.Level ?? 0), entry.Types ?? []))];

        /// <param name="Level">The number of the level: 1 for the Teams, 2 for the level above.</param>
        public sealed record LevelEntry(int? Level, IReadOnlyList<string>? Types);
    }
}
