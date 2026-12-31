using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/worktrackingsystemconnections/{workTrackingSystemConnectionId:int}/write-back-mappings")]
    [Route("api/latest/worktrackingsystemconnections/{workTrackingSystemConnectionId:int}/write-back-mappings")]
    [ApiController]
    [ReplacedByGraphQl]
    public class ConnectionWriteBackMappingsController(IWriteBackMappingsAdministration writeBackMappings, ILicenseService licenseService) : ControllerBase
    {
        [HttpGet]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<ConnectionWriteBackMappingsDto>> Get(int workTrackingSystemConnectionId)
            => Answer(await writeBackMappings.Read(workTrackingSystemConnectionId, HttpContext.RequestAborted));

        [HttpPut("{appliesTo}")]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<ConnectionWriteBackMappingsDto>> Set(int workTrackingSystemConnectionId, WriteBackAppliesTo appliesTo, [FromBody] ConnectionWriteBackMappingsSaveDto save)
        {
            ArgumentNullException.ThrowIfNull(save);

            return Answer(await writeBackMappings.Set(
                workTrackingSystemConnectionId,
                appliesTo,
                save.Mappings!.Select(mapping => mapping.ToModel(appliesTo)).ToList(),
                save.ConcurrencyToken!.Value,
                licenseService.CanUsePremiumFeatures(),
                HttpContext.RequestAborted));
        }

        private ActionResult<ConnectionWriteBackMappingsDto> Answer(WriteBackMappingsOutcome outcome)
            => outcome switch
            {
                WriteBackMappingsOutcome.Read read => Ok(ConnectionWriteBackMappingsDto.From(read.Mappings, read.ConcurrencyToken)),
                WriteBackMappingsOutcome.Saved saved => Ok(ConnectionWriteBackMappingsDto.From(saved.Mappings, saved.ConcurrencyToken)),
                WriteBackMappingsOutcome.ConnectionNotFound => NotFound(),
                WriteBackMappingsOutcome.ChangedMeanwhile => this.RefusedWithCode(
                    StatusCodes.Status409Conflict,
                    "connection-changed-meanwhile",
                    title: "This connection was changed meanwhile.",
                    detail: "Read the write-back mappings again and repeat the change."),
                WriteBackMappingsOutcome.NotLicensed => StatusCode(StatusCodes.Status403Forbidden, null),
                WriteBackMappingsOutcome.Refused refused => BadRequest(refused.Messages),
                _ => throw new InvalidOperationException($"The write-back mappings of a connection answered {outcome}, which they never answer."),
            };
    }
}
