using HotChocolate;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>How many units are set up on a connection.</summary>
    [GraphQLName("ConnectionUsage")]
    public sealed record ConnectionUsageAnswer(int LeafUnits, int UpperUnits)
    {
        public static ConnectionUsageAnswer Of(ConnectionUsage usage) => new(usage.Teams, usage.Portfolios);
    }
}
