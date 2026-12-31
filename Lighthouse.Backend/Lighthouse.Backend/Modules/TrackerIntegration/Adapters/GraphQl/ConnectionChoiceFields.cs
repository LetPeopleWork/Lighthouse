using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class ConnectionChoiceFields
    {
        [NeedsRight(RbacGuardRequirement.AnyScopedAdmin)]
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<ConnectionChoice> GetConnectionChoices([Service] IConnectionReader connections)
            => [.. connections.All().Select(ConnectionChoice.Of)];
    }
}
