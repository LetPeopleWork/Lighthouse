using System.Diagnostics;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class SaveWriteBackMappingsField
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public Task<WriteBackMappingsPayload> SaveWriteBackMappings(
            int connectionId,
            int level,
            WriteBackMappingsEditInput edit,
            [Service] IWriteBackMappingsAdministration writeBackMappings,
            [Service] ILicenseService licences,
            CancellationToken cancellationToken)
        {
            var appliesTo = WriteBackLevel.StoredAs(level);

            return ConnectionRefusal.WhenOvertaken(
                async () => Answer(await writeBackMappings.Set(connectionId, appliesTo, edit.Entered(appliesTo), edit.Version, licences.CanUsePremiumFeatures(), cancellationToken)),
                WriteBackMappingsPayload.Refused);
        }

        private static WriteBackMappingsPayload Answer(WriteBackMappingsOutcome outcome) => outcome switch
        {
            WriteBackMappingsOutcome.Saved saved => WriteBackMappingsPayload.Stored([.. saved.Mappings.Select(WriteBackMapping.Of)], saved.ConcurrencyToken),
            WriteBackMappingsOutcome.ChangedMeanwhile => WriteBackMappingsPayload.Refused(ConnectionRefusal.ChangedMeanwhile),
            WriteBackMappingsOutcome.NotLicensed => WriteBackMappingsPayload.Refused(ConnectionRefusal.NotPremium),
            WriteBackMappingsOutcome.Refused refused => WriteBackMappingsPayload.Refused(ConnectionRefusal.NotAccepted(refused.Messages)),
            WriteBackMappingsOutcome.ConnectionNotFound => throw ConnectionRefusal.NoSuchConnection(),
            _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
        };
    }
}
