using System.Diagnostics;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class SaveAdditionalFieldsField
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [AsksTheTracker]
        [UseResolverScope]
        public Task<AdditionalFieldsPayload> SaveAdditionalFields(int connectionId, AdditionalFieldsEditInput edit, [Service] IAdditionalFieldsAdministration additionalFields, CancellationToken cancellationToken)
            => ConnectionRefusal.WhenOvertaken(
                async () => Answer(await additionalFields.Set(connectionId, edit.Entered(), edit.Version, edit.StartUpdates, cancellationToken)),
                AdditionalFieldsPayload.Refused);

        private static AdditionalFieldsPayload Answer(AdditionalFieldsOutcome outcome) => outcome switch
        {
            AdditionalFieldsOutcome.Saved saved => AdditionalFieldsPayload.Stored([.. saved.Fields.Select(AdditionalField.Of)], saved.ConcurrencyToken),
            AdditionalFieldsOutcome.ChangedMeanwhile => AdditionalFieldsPayload.Refused(ConnectionRefusal.ChangedMeanwhile),
            AdditionalFieldsOutcome.NotLicensed => AdditionalFieldsPayload.Refused(ConnectionRefusal.NotPremium),
            AdditionalFieldsOutcome.InUse inUse => AdditionalFieldsPayload.Refused(ConnectionRefusal.FieldInUse(inUse.Refusal)),
            AdditionalFieldsOutcome.NotAccepted notAccepted => AdditionalFieldsPayload.Refused(ConnectionRefusal.NotAccepted([notAccepted.Message])),
            AdditionalFieldsOutcome.ConnectionNotFound => throw ConnectionRefusal.NoSuchConnection(),
            _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
        };
    }
}
