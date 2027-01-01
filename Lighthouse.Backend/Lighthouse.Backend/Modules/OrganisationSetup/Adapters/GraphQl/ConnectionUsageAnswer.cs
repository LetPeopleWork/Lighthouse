using HotChocolate;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>How many units are set up on a connection.</summary>
    [GraphQLName("ConnectionUsage")]
    public sealed record ConnectionUsageAnswer(int LeafUnits, int UpperUnits, IReadOnlyList<ConnectionUsageLevelAnswer> Levels)
    {
        public static ConnectionUsageAnswer Of(ConnectionUsage usage)
            => new(usage.LeafUnits, usage.UpperUnits, [.. usage.Levels.Select(level => new ConnectionUsageLevelAnswer(level.Level, level.UnitCount))]);
    }

    /// <summary>How many units of one level are set up on a connection.</summary>
    [GraphQLName("ConnectionUsageLevel")]
    public sealed record ConnectionUsageLevelAnswer(int Level, int UnitCount);
}
