using System.Diagnostics;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class RefreshEveryUnitField
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> RefreshEveryUnit([Service] EveryUnitRefresh everyUnit, CancellationToken cancellationToken)
        {
            var outcome = await everyUnit.Request(cancellationToken);
            return outcome switch
            {
                RefreshOfEveryUnit.Queued => SetUpPayload.Done,
                RefreshOfEveryUnit.NotPremium => SetUpPayload.Refused(SetUpRefusal.NotPremium),
                _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
            };
        }
    }
}
