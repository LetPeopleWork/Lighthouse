using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.API.DTO
{
    /// <param name="Level">The number of the level, as in the levels answer.</param>
    /// <param name="MappedOn">The names of the connections that map the level, in alphabetical order; empty when none does.</param>
    public sealed record LevelMappedOnDto(int Level, IReadOnlyList<string> MappedOn)
    {
        public static LevelMappedOnDto From(LevelMappedOn mapped)
            => new(mapped.Level.ToNumber(), mapped.ConnectionNames);
    }
}
