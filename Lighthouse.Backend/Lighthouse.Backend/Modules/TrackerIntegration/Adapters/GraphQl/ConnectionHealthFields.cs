using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class ConnectionHealthFields
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [Cost(10)]
        [SafeToCompress]
        public async Task<IReadOnlyList<ConnectionHealth>> GetConnectionHealth([Service] IConnectionHealthQuery health)
            => [.. (await health.GetHealthAsync()).Select(ConnectionHealth.Of)];
    }
}
