using System.Diagnostics;
using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class UpgradeNoteFields
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [Cost(10)]
        [UseResolverScope]
        public async Task<UpgradeNotesAnswer> GetUpgradeNotes([Service] IOrganisationStructureQuery structure, CancellationToken cancellationToken)
            => UpgradeNotesAnswer.Of(await structure.UpgradeNotes(cancellationToken));
    }

    [ExtendObjectType("Mutation")]
    public class DismissUpgradeNoteField
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> DismissUpgradeNote(int connectionId, string type, [Service] IUpgradeNoteDismissal dismissal)
        {
            var outcome = await dismissal.DismissTypeOnBothLevels(connectionId, type);
            return outcome switch
            {
                LevelWriteOutcome.Done => SetUpPayload.Done,
                LevelWriteOutcome.NotFound => SetUpPayload.Refused(SetUpRefusal.NotFound(LevelSentences.NoSuchUpgradeNote)),
                _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
            };
        }
    }
}
