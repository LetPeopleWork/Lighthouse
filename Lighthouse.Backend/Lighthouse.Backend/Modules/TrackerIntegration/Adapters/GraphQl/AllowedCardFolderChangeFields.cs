using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class AllowedCardFolderChangeFields
    {
        // A drive that is silent is given up after a minute, and only then is there a sentence to answer. A request that asks no
        // tracker would be ended before that.
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [AsksTheTracker]
        public async Task<AllowedCardFoldersPayload> AddAllowedCardFolder(string folder, [Service] AllowedCardFolders folders, CancellationToken cancellationToken)
        {
            var refusal = await folders.Add(folder, cancellationToken) is AllowedFolderVerdict.Refused refused ? new AllowedCardFolderRefusal(refused.Message) : null;
            return new AllowedCardFoldersPayload(await folders.List(), refusal);
        }

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        public async Task<AllowedCardFoldersPayload> RemoveAllowedCardFolder(string folder, [Service] AllowedCardFolders folders)
        {
            await folders.Remove(folder);
            return new AllowedCardFoldersPayload(await folders.List(), null);
        }
    }
}
