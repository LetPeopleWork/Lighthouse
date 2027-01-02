using System.Diagnostics;
using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class MappingCopyFields
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [Cost(10)]
        [SafeToCompress]
        [UseResolverScope]
        public async Task<MappingCopyPreviewPayload> GetMappingCopyPreview(int connectionId, int from, [Service] IConnectionMappingAdministration mappings)
        {
            var read = await mappings.CopyPreview(connectionId, from);
            return read switch
            {
                CopyPreviewRead.Found found => MappingCopyPreviewPayload.Of(found.Preview),
                CopyPreviewRead.ConnectionNotFound missing => throw MappingRefusal.NoSuchConnection(missing.ConnectionId).AsError(),
                CopyPreviewRead.SameConnection => Refused(MappingSentences.SameConnection),
                CopyPreviewRead.DifferentTrackerKind => Refused(MappingSentences.DifferentTrackerKind),
                CopyPreviewRead.ConnectorUsesNoItemTypes => Refused(MappingSentences.ConnectorUsesNoItemTypes),
                _ => throw new UnreachableException($"No answer is written for {read.GetType().Name}."),
            };
        }

        private static MappingCopyPreviewPayload Refused(string sentence) => MappingCopyPreviewPayload.Refused(SetUpRefusal.NotAccepted(sentence));
    }
}
