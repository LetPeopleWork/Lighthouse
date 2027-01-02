using HotChocolate;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <param name="WritesBack">Whether write-back can be set up on this level.</param>
    /// <param name="DefaultsVersion">A save of the defaults names it; none while nothing is stored for the level.</param>
    /// <param name="OfferedDefaults">The settings this level holds; the value of any other setting means nothing.</param>
    [GraphQLName("MappedLevel")]
    public sealed record MappedLevelAnswer(
        int Level,
        int UnitCount,
        bool WritesBack,
        IReadOnlyList<MappedType> Types,
        string? DefaultsVersion,
        IReadOnlyList<SharedSetting> OfferedDefaults,
        LevelDefaultsAnswer? Defaults)
    {
        internal static MappedLevelAnswer Of(MappedLevel level, LevelDefaultsOnLevel? defaults) => new(
            level.Level.ToNumber(),
            level.UnitCount,
            level.WriteBackScope is not null,
            level.Types,
            defaults?.Version?.ToString(),
            defaults is null ? [] : [.. defaults.Offered.Order()],
            defaults is null ? null : LevelDefaultsAnswer.Of(defaults.Values));
    }
}
