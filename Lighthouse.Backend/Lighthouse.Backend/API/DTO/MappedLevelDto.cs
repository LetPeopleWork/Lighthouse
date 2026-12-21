using System.Text.Json.Serialization;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.API.DTO
{
    /// <param name="Level">The number of the level: 1 for the Teams, 2 for the level above.</param>
    public sealed record MappedLevelDto(int Level, int UnitCount, IReadOnlyList<MappedType> Types)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public LevelDefaultsDto? Defaults { get; init; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? DefaultsVersion { get; init; }

        public static MappedLevelDto From(MappedLevel level) => new(level.Level.ToNumber(), level.UnitCount, level.Types);

        public static MappedLevelDto From(MappedLevel level, LevelDefaultsOnLevel? defaults)
            => From(level) with
            {
                Defaults = defaults is null ? null : LevelDefaultsDto.From(defaults),
                DefaultsVersion = defaults?.Version?.ToString(),
            };
    }
}
