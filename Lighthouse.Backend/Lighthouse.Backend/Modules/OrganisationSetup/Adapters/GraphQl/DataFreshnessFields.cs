using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class DataFreshnessFields
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [Cost(10)]
        public async Task<IReadOnlyList<LevelFreshness>> GetDataFreshness([Service] ILevelFreshnessSettings freshness, CancellationToken cancellationToken)
            => [.. (await freshness.All(cancellationToken))
                .Select(value => new LevelFreshness(value.Key.ToNumber(), value.Value))
                .OrderBy(value => value.Level)];
    }
}
