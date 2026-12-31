using System.Diagnostics;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>
    /// Creating and editing a connection. Each change has services of its own, so that what a refused one had already filled
    /// in cannot be stored by the next change of the same request.
    /// </summary>
    [ExtendObjectType("Mutation")]
    public class ConnectionChangeFields
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<ConnectionPayload> CreateConnection(NewConnectionInput connection, [Service] ConnectionChanges changes)
            => Answer(await changes.Create(connection.Entered()));

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public Task<ConnectionPayload> EditConnection(int id, ConnectionEditInput edit, [Service] ConnectionChanges changes)
            => ConnectionRefusal.WhenOvertaken(async () => Answer(await changes.Edit(edit.Entered(id))), ConnectionPayload.Refused);

        private static ConnectionPayload Answer(ConnectionChangeOutcome outcome) => outcome switch
        {
            ConnectionChangeOutcome.Stored stored => ConnectionPayload.Stored(stored.Connection.Id),
            ConnectionChangeOutcome.ChangedMeanwhile => ConnectionPayload.Refused(ConnectionRefusal.ChangedMeanwhile),
            ConnectionChangeOutcome.SecretNeeded => ConnectionPayload.Refused(ConnectionRefusal.SecretNeeded),
            // Nobody sent a mapping here: one that is stored was accepted before the rule about it existed.
            ConnectionChangeOutcome.NotAccepted.MappingsRefused mappings => ConnectionPayload.Refused(ConnectionRefusal.NotAccepted(mappings.Reasons)),
            ConnectionChangeOutcome.NotAccepted.TrackerNotOffered notOffered => ConnectionPayload.Refused(ConnectionRefusal.NotAccepted([notOffered.Reason])),
            ConnectionChangeOutcome.NotFound => throw ConnectionRefusal.NoSuchConnection(),
            // The others are about additional fields and defaults, which cannot be sent here.
            _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
        };
    }
}
