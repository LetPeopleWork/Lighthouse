using System.Diagnostics;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class DeleteConnectionField
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        public async Task<DeleteConnectionPayload> DeleteConnection(int id, [Service] ConnectionRemoval removal)
            => await removal.Remove(id) switch
            {
                ConnectionRemovalOutcome.Removed => new DeleteConnectionPayload(null),
                ConnectionRemovalOutcome.InUse inUse => new DeleteConnectionPayload(new DeleteConnectionRefusal(DeleteConnectionRefusalReason.InUse, inUse.Reason)),
                ConnectionRemovalOutcome.NotFound => throw ConnectionFields.NoSuchConnection(),
                var outcome => throw new UnreachableException($"No answer is written for {outcome}."),
            };
    }
}
