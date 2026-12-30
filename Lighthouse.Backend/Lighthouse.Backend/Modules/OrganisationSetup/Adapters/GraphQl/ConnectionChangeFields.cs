using System.Diagnostics;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Microsoft.EntityFrameworkCore;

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
        public async Task<ConnectionPayload> EditConnection(int id, ConnectionEditInput edit, [Service] ConnectionChanges changes)
        {
            try
            {
                return Answer(await changes.Edit(edit.Entered(id)));
            }
            catch (DbUpdateConcurrencyException)
            {
                // Someone else's save was written between reading the connection and writing this one.
                return ConnectionPayload.Refused(ConnectionRefusal.ChangedMeanwhile);
            }
        }

        private static ConnectionPayload Answer(ConnectionChangeOutcome outcome) => outcome switch
        {
            ConnectionChangeOutcome.Stored stored => ConnectionPayload.Stored(stored.Connection.Id),
            ConnectionChangeOutcome.ChangedMeanwhile => ConnectionPayload.Refused(ConnectionRefusal.ChangedMeanwhile),
            ConnectionChangeOutcome.SecretNeeded => ConnectionPayload.Refused(ConnectionRefusal.SecretNeeded),
            // Nobody sent a mapping here: one that is stored was accepted before the rule about it existed.
            ConnectionChangeOutcome.NotAccepted.MappingsRefused mappings => ConnectionPayload.Refused(ConnectionRefusal.NotAccepted(mappings.Reasons)),
            ConnectionChangeOutcome.NotFound => throw new GraphQLException(ErrorBuilder.New().SetMessage("No such connection.").SetCode(UnitRefusalCodes.NotFound).Build()),
            // The others are about additional fields and defaults, which cannot be sent here.
            _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
        };
    }
}
