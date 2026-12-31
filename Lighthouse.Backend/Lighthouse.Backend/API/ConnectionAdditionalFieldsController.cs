using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/worktrackingsystemconnections/{workTrackingSystemConnectionId:int}/additional-fields")]
    [Route("api/latest/worktrackingsystemconnections/{workTrackingSystemConnectionId:int}/additional-fields")]
    [ApiController]
    [ReplacedByGraphQl]
    public class ConnectionAdditionalFieldsController(IAdditionalFieldsAdministration additionalFields) : ControllerBase
    {
        [HttpGet]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<ConnectionAdditionalFieldsDto>> Get(int workTrackingSystemConnectionId)
            => Answer(await additionalFields.Read(workTrackingSystemConnectionId, HttpContext.RequestAborted));

        [HttpPut]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<ConnectionAdditionalFieldsDto>> Set(int workTrackingSystemConnectionId, [FromBody] ConnectionAdditionalFieldsSaveDto save)
        {
            ArgumentNullException.ThrowIfNull(save);

            return Answer(await additionalFields.Set(
                workTrackingSystemConnectionId,
                save.Fields!.Select(field => field.ToModel()).ToList(),
                save.ConcurrencyToken!.Value,
                save.StartUpdates!.Value,
                HttpContext.RequestAborted));
        }

        private ActionResult<ConnectionAdditionalFieldsDto> Answer(AdditionalFieldsOutcome outcome)
            => outcome switch
            {
                AdditionalFieldsOutcome.Read read => Ok(ConnectionAdditionalFieldsDto.From(read.Fields, read.ConcurrencyToken)),
                AdditionalFieldsOutcome.Saved saved => Ok(ConnectionAdditionalFieldsDto.From(saved.Fields, saved.ConcurrencyToken)),
                AdditionalFieldsOutcome.ConnectionNotFound => NotFound(),
                AdditionalFieldsOutcome.ChangedMeanwhile => this.RefusedWithCode(
                    StatusCodes.Status409Conflict,
                    "connection-changed-meanwhile",
                    title: "This connection was changed meanwhile.",
                    detail: "Read the Additional Fields again and repeat the change."),
                AdditionalFieldsOutcome.NotLicensed => StatusCode(StatusCodes.Status403Forbidden, null),
                AdditionalFieldsOutcome.NotAccepted notAccepted => this.RefusedWithCode(
                    StatusCodes.Status400BadRequest,
                    "additional-fields-not-accepted",
                    title: "The work tracking system does not accept these Additional Fields.",
                    detail: notAccepted.Message),
                AdditionalFieldsOutcome.InUse inUse => this.RefusedWithCode(
                    StatusCodes.Status409Conflict,
                    "additional-field-in-use",
                    title: "An Additional Field this save removes is still in use.",
                    detail: inUse.Refusal),
                _ => throw new InvalidOperationException($"The Additional Fields of a connection answered {outcome}, which they never answer."),
            };
    }
}
