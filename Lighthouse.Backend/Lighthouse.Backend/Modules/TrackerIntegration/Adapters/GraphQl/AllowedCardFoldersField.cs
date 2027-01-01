using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class AllowedCardFoldersField
    {
        /// <summary>The folders of the server that Lighthouse may read, each with everything below it.</summary>
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [Cost(10)]
        public Task<IReadOnlyList<string>> GetAllowedCardFolders([Service] AllowedCardFolders folders) => folders.List();
    }
}
