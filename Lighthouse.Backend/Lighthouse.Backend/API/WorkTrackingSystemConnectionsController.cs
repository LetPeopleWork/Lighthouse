using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Models.Validation;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    [ReplacedByGraphQl]
    public class WorkTrackingSystemConnectionsController : ControllerBase
    {
        private readonly IOfferedTrackers offeredTrackers;
        private readonly IWorkTrackingSystemFactory workTrackingSystemFactory;
        private readonly IConnectionReader connections;
        private readonly ConnectionList connectionList;
        private readonly ConnectionChanges connectionChanges;
        private readonly IConnectionAddress connectionAddress;
        private readonly ILicenseService licenseService;
        private readonly IWorkTrackingSystemConnectionUsage connectionUsage;
        private readonly IConnectionValidationService connectionValidationService;

        public WorkTrackingSystemConnectionsController(
            IOfferedTrackers offeredTrackers, IWorkTrackingSystemFactory workTrackingSystemFactory, IConnectionReader connections, ConnectionList connectionList, ConnectionChanges connectionChanges, IConnectionAddress connectionAddress, ILicenseService licenseService, IWorkTrackingSystemConnectionUsage connectionUsage,
            IConnectionValidationService connectionValidationService)
        {
            this.offeredTrackers = offeredTrackers;
            this.workTrackingSystemFactory = workTrackingSystemFactory;
            this.connections = connections;
            this.connectionList = connectionList;
            this.connectionChanges = connectionChanges;
            this.connectionAddress = connectionAddress;
            this.licenseService = licenseService;
            this.connectionUsage = connectionUsage;
            this.connectionValidationService = connectionValidationService;
        }

        [SignedInOnly("Lists the default connection template of each offered tracker and reads no stored connection.")]
        [HttpGet("supported")]
        public ActionResult<IEnumerable<WorkTrackingSystemConnectionDto>> GetSupportedWorkTrackingSystemConnections()
        {
            var templates = offeredTrackers.All
                .Select(tracker => new WorkTrackingSystemConnectionDto(workTrackingSystemFactory.CreateDefaultConnectionForWorkTrackingSystem(tracker)))
                .ToList();
            return Ok(templates);
        }

        [HttpGet]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public ActionResult<IEnumerable<WorkTrackingSystemConnectionDto>> GetWorkTrackingSystemConnections()
        {
            var stored = connections.All();
            var usageByConnectionId = connectionUsage.ByConnection();
            var followerGroupsByConnectionId = connectionUsage.FollowerGroupsByConnection();

            var connectionDtos = stored.Zip(connectionList.Of(stored), (connection, listed) => new WorkTrackingSystemConnectionDto(connection, listed)
                .WithUsage(
                    usageByConnectionId.GetValueOrDefault(listed.Id, ConnectionUsage.Unused),
                    followerGroupsByConnectionId.GetValueOrDefault(listed.Id) ?? []));
            return Ok(connectionDtos);
        }

        [HttpGet("summary")]
        [RbacGuard(RbacGuardRequirement.AnyScopedAdmin)]
        public ActionResult<IEnumerable<WorkTrackingSystemConnectionSummaryDto>> GetWorkTrackingSystemConnectionSummaries()
        {
            var existingConnections = connections.All();

            var summaries = existingConnections.Select(c => new WorkTrackingSystemConnectionSummaryDto(c));
            return Ok(summaries);
        }

        [HttpPost]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<WorkTrackingSystemConnectionDto>> CreateNewWorkTrackingSystemConnectionAsync([FromBody] WorkTrackingSystemConnectionDto newConnection)
        {
            if (newConnection.Defaults is { } defaults && DefaultsNamedIn(defaults) is { Count: > 0 } named)
            {
                return RefusedAsNamedOnCreate(named);
            }

            var outcome = await connectionChanges.Create(newConnection.ToNewConnection());
            return outcome switch
            {
                ConnectionChangeOutcome.Stored created => Ok(new WorkTrackingSystemConnectionDto(created.Connection)),
                ConnectionChangeOutcome.NotAccepted.MappingsRefused mappings => BadRequest(mappings.Reasons),
                ConnectionChangeOutcome.NotAccepted.TrackerNotOffered notOffered => this.RefusedWithCode(
                    StatusCodes.Status400BadRequest,
                    "tracker-not-offered",
                    title: "This tracker is not offered.",
                    detail: notOffered.Reason),
                ConnectionChangeOutcome.NotLicensed => StatusCode(StatusCodes.Status403Forbidden, null),
                _ => throw new UnreachableException($"No answer is written for {outcome}."),
            };
        }

        [HttpPost("validate")]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<object>> ValidateConnection(WorkTrackingSystemConnectionDto connectionDto)
        {
            var connection = connectionDto.ToNewConnection().AsConnection(connectionAddress, connectionDto.Id);

            // Validating stores nothing and every save judges the field limit itself. Judged here for a stored connection,
            // it would stop one already over the limit from being renamed, so only a connection being created is judged.
            if (connectionDto.Id == 0 && !connection.AdditionalFieldDefinitions.SupportsAdditionalFields(licenseService))
            {
                return StatusCode(StatusCodes.Status403Forbidden, ConnectionValidationResult.Failure(
                    "license_limit_exceeded",
                    "You've exceeded the number of additional fields allowed on your plan."));
            }

            if (!connection.WriteBackMappingDefinitions.SupportsWriteBackMappings(licenseService))
            {
                return StatusCode(StatusCodes.Status403Forbidden, ConnectionValidationResult.Failure(
                    "license_limit_exceeded",
                    "Write-back mappings are not available on your current plan."));
            }

            var validationResult = await connectionValidationService.Validate(connection);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult);
            }

            return Ok(validationResult);
        }

        private static List<string> DefaultsNamedIn(ConnectionDefaultsDto defaults)
            => [.. defaults.Named().Select(WorkTrackingSystemConnectionDto.NameOf), .. defaults.NamedButNotHeld()];

        // The connection page offers its defaults only once the connection exists, and a default set while
        // creating one would otherwise be dropped without a word.
        private ObjectResult RefusedAsNamedOnCreate(List<string> named)
            => this.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                "connection-default-on-create",
                title: "A connection being created cannot hold defaults yet.",
                detail: $"Create the connection first, then set these on it: {string.Join(", ", named)}.");
    }
}
