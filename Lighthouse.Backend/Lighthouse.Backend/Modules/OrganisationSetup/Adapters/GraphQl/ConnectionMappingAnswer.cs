using HotChocolate;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>The item types a connection lists on each level, and what the units of that level follow.</summary>
    /// <param name="Version">A change of the item types names it, and is refused when the mapping changed since.</param>
    [GraphQLName("ConnectionMapping")]
    public sealed record ConnectionMappingAnswer(int ConnectionId, bool UsesItemTypes, string Version, IReadOnlyList<MappedLevelAnswer> Levels)
    {
        internal static ConnectionMappingAnswer Of(ConnectionMappingDetail mapping, LevelDefaultsRead defaults)
        {
            var byLevel = defaults is LevelDefaultsRead.Found found ? found.Levels.ToDictionary(level => level.Level) : [];
            return new(mapping.ConnectionId, mapping.UsesItemTypes, mapping.Version, [.. mapping.Levels.Select(level => MappedLevelAnswer.Of(level, byLevel.GetValueOrDefault(level.Level)))]);
        }
    }
}
