using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/worktrackingsystemconnections/{workTrackingSystemConnectionId:int}")]
    [Route("api/latest/worktrackingsystemconnections/{workTrackingSystemConnectionId:int}")]
    [ApiController]
    // S6960 sees the save use none of the services that reading and deleting use, because what changes a
    // connection reads it as well. It is still one job: reading, saving and deleting one
    // connection, behind one route. Splitting it would put that route in two controllers.
#pragma warning disable S6960
    [ReplacedByGraphQl]
    public class WorkTrackingSystemConnectionController(
        IConnectionReader connectionReader,
        ConnectionRemoval connectionRemoval,
        IWorkTrackingConnectorFactory workTrackingConnectorFactory,
        ConnectionChanges connectionChanges)
        : ControllerBase
#pragma warning restore S6960
    {
        [HttpGet]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<WorkTrackingSystemConnectionDto>> GetWorkTrackingSystemConnection(int workTrackingSystemConnectionId)
        {
            return await this.GetEntityByIdAnExecuteAction(connectionReader, workTrackingSystemConnectionId, connection =>
            {
                var connector = workTrackingConnectorFactory.GetWorkTrackingConnector(connection.WorkTrackingSystem);
                var served = connection.AdditionalFieldsAsServed(connector.GetPredefinedAdditionalFields(connection));
                return Task.FromResult(new WorkTrackingSystemConnectionDto(connection, served));
            });
        }

        [HttpPut]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<WorkTrackingSystemConnectionDto>> UpdateWorkTrackingSystemConnectionAsync(
            int workTrackingSystemConnectionId,
            [FromBody] WorkTrackingSystemConnectionDto updatedConnection,
            [FromQuery] bool startUpdates = true)
        {
            var outcome = await connectionChanges.Edit(updatedConnection.ToEdit(workTrackingSystemConnectionId, startUpdates));
            return outcome switch
            {
                ConnectionChangeOutcome.Stored stored => Ok(new WorkTrackingSystemConnectionDto(stored.Connection)),
                ConnectionChangeOutcome.NotFound => NotFound(),
                // The stale answer is the one every other stale save gets, so it is raised the way they raise it.
                ConnectionChangeOutcome.ChangedMeanwhile => throw new DbUpdateConcurrencyException($"Connection {workTrackingSystemConnectionId} was saved by someone else after this copy was read."),
                ConnectionChangeOutcome.SecretNeeded => RefusedAsNeedingTheSecretAgain(),
                ConnectionChangeOutcome.NotLicensed => StatusCode(StatusCodes.Status403Forbidden, null),
                ConnectionChangeOutcome.NotAccepted refused => AnswerTo(refused),
                _ => throw new UnreachableException($"No answer is written for {outcome}."),
            };
        }

        private ActionResult AnswerTo(ConnectionChangeOutcome.NotAccepted refused)
            => refused switch
            {
                ConnectionChangeOutcome.NotAccepted.OptionsLeftOut => RefusedAsLeavingTheOptionsOut(),
                ConnectionChangeOutcome.NotAccepted.MappingsRefused mappings => BadRequest(mappings.Reasons),
                ConnectionChangeOutcome.NotAccepted.FieldsInUse inUse => RefusedAsRemovingAFieldInUse(inUse.Fields),
                ConnectionChangeOutcome.NotAccepted.DefaultsNotSupported defaults => RefusedAsUnsupported(defaults),
                ConnectionChangeOutcome.NotAccepted.ParentSourcesNotKept sources => RefusedAsParentSourcesThatCannotBeKept(sources),
                ConnectionChangeOutcome.NotAccepted.DefaultNamesNoField naming => RefusedAsNamingNoFieldOfTheConnection(naming.Setting),
                _ => throw new UnreachableException($"No answer is written for {refused}."),
            };

        [HttpDelete]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult> DeleteWorkTrackingSystemConnectionAsync(int workTrackingSystemConnectionId)
        {
            var outcome = await connectionRemoval.Remove(workTrackingSystemConnectionId);
            return outcome switch
            {
                ConnectionRemovalOutcome.NotFound => NotFound(),
                ConnectionRemovalOutcome.InUse inUse => Conflict(inUse.Reason),
                ConnectionRemovalOutcome.Removed => Ok(),
                _ => throw new UnreachableException($"No answer is written for {outcome}."),
            };
        }

        private ObjectResult RefusedAsUnsupported(ConnectionChangeOutcome.NotAccepted.DefaultsNotSupported defaults)
            => this.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                "connection-default-not-supported",
                title: "This connection cannot hold these defaults.",
                detail: $"Not supported for this connection by this version of Lighthouse: {string.Join(", ", defaults.Settings.Select(WorkTrackingSystemConnectionDto.NameOf).Concat(defaults.UnknownNames))}.");

        private ObjectResult RefusedAsParentSourcesThatCannotBeKept(ConnectionChangeOutcome.NotAccepted.ParentSourcesNotKept refused)
        {
            var owners = refused.HeldFor == DefaultHeldFor.Teams ? "Teams" : "Portfolios";
            var why = ParentSourcesOutcome.ReasonOf(refused.Violations);

            return this.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                "connection-parent-sources-refused",
                title: $"The {owners}' default names parent sources that cannot be kept.",
                detail: $"{why}. Nothing was saved.");
        }

        private ObjectResult RefusedAsNamingNoFieldOfTheConnection(ConnectionDefaultSetting namingNoField)
            => this.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                "connection-default-field-unknown",
                title: "A default names a field this connection does not have.",
                detail: $"Not an Additional Field of this connection: {WorkTrackingSystemConnectionDto.NameOf(namingNoField)}.");

        private ActionResult RefusedAsLeavingTheOptionsOut()
        {
            ModelState.AddModelError("options", "This save leaves out the options, which hold the connection's address. Send them as they were read.");
            return ValidationProblem(ModelState);
        }

        private ObjectResult RefusedAsNeedingTheSecretAgain()
            => this.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                "secret-required-for-address-change",
                title: "The address of this connection changed.",
                detail: "Enter the secret again to save this connection.");

        private ObjectResult RefusedAsRemovingAFieldInUse(IReadOnlyList<AdditionalFieldInUse> fieldsInUse)
            => this.RefusedWithCode(
                StatusCodes.Status409Conflict,
                "additional-field-in-use",
                title: "An Additional Field this save removes is still in use.",
                detail: AdditionalFieldInUse.Refusal(fieldsInUse));
    }
}
