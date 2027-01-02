using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/connection-mappings")]
    [Route("api/latest/connection-mappings")]
    [ApiController]
    [Authorize]
#pragma warning disable S6960 // Every route of a connection mapping, reads and writes alike, lives in this one controller so the mapping API is found in one place; the rule would split the reads from the writes.
    public class ConnectionMappingsController(IConnectionMappingAdministration mappingAdministration, ILevelDefaultsAdministration levelDefaultsAdministration) : ControllerBase
    {
        private readonly IConnectionMappingAdministration mappingAdministration = mappingAdministration ?? throw new ArgumentNullException(nameof(mappingAdministration));

        private readonly ILevelDefaultsAdministration levelDefaultsAdministration = levelDefaultsAdministration ?? throw new ArgumentNullException(nameof(levelDefaultsAdministration));

        [SignedInOnly("How a connection's item types are mapped onto the levels, the same for everybody and not specific to any Team or Portfolio.")]
        [HttpGet("{connectionId:int}")]
        [ReplacedByGraphQl]
        public async Task<ActionResult<ConnectionMappingDto>> GetMapping(int connectionId)
        {
            var read = await mappingAdministration.Read(connectionId);
            return read switch
            {
                MappingRead.Found found => Ok(ConnectionMappingDto.From(found.Mapping, await levelDefaultsAdministration.Read(connectionId, HttpContext.RequestAborted))),
                MappingRead.ConnectionNotFound => this.ConnectionNotFound(connectionId),
                _ => throw new InvalidOperationException($"Reading the mapping of connection {connectionId} answered {read}, which a read never answers."),
            };
        }

        [SignedInOnly("The types a new connection of a tracker starts with are the same for everybody and name no Team or Portfolio.")]
        [HttpGet("proposals")]
        [ReplacedByGraphQl]
        public async Task<ActionResult<IReadOnlyList<ProposedLevelDto>>> GetProposals([FromQuery] WorkTrackingSystems? tracker)
        {
            if (tracker is null || !Enum.IsDefined(tracker.Value))
            {
                return BadRequest("WHAT: the proposals were asked for without a known tracker. WHY: each tracker proposes its own item types. HOW: add the query tracker with the name of a work tracking system, such as Jira.");
            }

            var proposed = await mappingAdministration.Proposals(tracker.Value);
            return Ok(proposed.Select(ProposedLevelDto.From).ToList());
        }

        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        [HttpPut("{connectionId:int}/starting-types")]
        [ReplacedByGraphQl]
        public async Task<ActionResult> SetStartingTypes(int connectionId, [FromBody] StartingTypesRequest request)
        {
            var outcome = await mappingAdministration.SetStartingTypes(connectionId, request.ToLevelTypes());
            return Answer(outcome, connectionId, request.Levels is { Count: > 0 } entries ? entries[0].Level ?? 0 : 0);
        }

        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        [HttpGet("{connectionId:int}/levels/{level:int}/readers")]
        [ReplacedByGraphQl]
        public async Task<ActionResult<IReadOnlyList<UnitReadingDto>>> GetReaders(int connectionId, int level, [FromQuery] string? type)
        {
            var read = await mappingAdministration.ReadersOf(connectionId, LevelId.FromNumber(level), type ?? string.Empty);
            return read switch
            {
                ReadersRead.Found found => Ok(found.Units.Select(UnitReadingDto.From).ToList()),
                ReadersRead.ConnectionNotFound => this.ConnectionNotFound(connectionId),
                ReadersRead.LevelNotFound => this.LevelNotFound(level),
                _ => throw new InvalidOperationException($"Reading who reads {type} on level {level} of connection {connectionId} answered {read}, which a readers read never answers."),
            };
        }

        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        [HttpPost("{connectionId:int}/levels/{level:int}/types")]
        [ReplacedByGraphQl]
        public async Task<ActionResult> AddType(int connectionId, int level, [FromBody] ItemTypeAddRequest request)
        {
            var outcome = await mappingAdministration.Add(connectionId, LevelId.FromNumber(level), request.Type ?? string.Empty, request.Version ?? string.Empty);
            return Answer(outcome, connectionId, level);
        }

        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        [HttpPost("{connectionId:int}/levels/{level:int}/removals")]
        [ReplacedByGraphQl]
        public async Task<ActionResult> RemoveType(int connectionId, int level, [FromBody] ItemTypeRemovalRequest request)
        {
            var confirmedUnits = (request.ConfirmedUnits ?? []).Select(unit => unit.ToUnitId()).ToList();
            var outcome = await mappingAdministration.Remove(connectionId, LevelId.FromNumber(level), request.Type ?? string.Empty, request.Version ?? string.Empty, confirmedUnits);
            return Answer(outcome, connectionId, level);
        }

        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        [HttpPut("{connectionId:int}/levels/{level:int}/defaults")]
        [ReplacedByGraphQl]
        public async Task<ActionResult> SetLevelDefaults(int connectionId, int level, [FromBody] LevelDefaultsSaveDto request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var outcome = await levelDefaultsAdministration.Set(connectionId, LevelId.FromNumber(level), request.ToEdit(), request.VersionSent(), request.StartUpdates ?? false, HttpContext.RequestAborted);
            return outcome switch
            {
                LevelDefaultsWriteOutcome.Done => NoContent(),
                LevelDefaultsWriteOutcome.ConnectionNotFound => this.ConnectionNotFound(connectionId),
                LevelDefaultsWriteOutcome.LevelNotFound => this.LevelNotFound(level),
                LevelDefaultsWriteOutcome.ChangedMeanwhile => this.MappingChangedMeanwhile(),
                LevelDefaultsWriteOutcome.Refused refused => this.LevelDefaultsRefused(refused),
                _ => throw new InvalidOperationException($"Setting the defaults of level {level} on connection {connectionId} answered {outcome}, which a defaults write never answers."),
            };
        }

        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        [HttpGet("{connectionId:int}/copy-preview")]
        public async Task<ActionResult<MappingCopyPreviewDto>> GetCopyPreview(int connectionId, [FromQuery] int from)
        {
            var read = await mappingAdministration.CopyPreview(connectionId, from);
            return read switch
            {
                CopyPreviewRead.Found found => Ok(MappingCopyPreviewDto.From(found.Preview)),
                CopyPreviewRead.ConnectionNotFound => await MissingConnectionOfCopy(connectionId, from),
                CopyPreviewRead.SameConnection => this.SameConnection(),
                CopyPreviewRead.DifferentTrackerKind => this.DifferentTrackerKind(),
                CopyPreviewRead.ConnectorUsesNoItemTypes => this.ConnectorUsesNoItemTypes(),
                _ => throw new InvalidOperationException($"Previewing the copy onto connection {connectionId} from {from} answered {read}, which a preview never answers."),
            };
        }

        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        [HttpPost("{connectionId:int}/copies")]
        public async Task<ActionResult> CopyMapping(int connectionId, [FromBody] MappingCopyRequest request)
        {
            var confirmedUnits = (request.ConfirmedUnits ?? []).Select(unit => unit.ToUnitId()).ToList();
            var from = request.From ?? 0;
            var outcome = await mappingAdministration.Copy(connectionId, from, request.TargetVersion ?? string.Empty, request.SourceVersion ?? string.Empty, confirmedUnits);
            return outcome is MappingWriteOutcome.ConnectionNotFound
                ? await MissingConnectionOfCopy(connectionId, from)
                : Answer(outcome, connectionId, 0);
        }

        // A copy names two connections; the refusal names the one that does not exist, the source when the target is there.
        private async Task<ActionResult> MissingConnectionOfCopy(int targetId, int sourceId)
        {
            var target = await mappingAdministration.Read(targetId);
            return this.ConnectionNotFound(target is MappingRead.ConnectionNotFound ? targetId : sourceId);
        }

        private ActionResult Answer(MappingWriteOutcome outcome, int connectionId, int level)
            => outcome switch
            {
                MappingWriteOutcome.Done => NoContent(),
                MappingWriteOutcome.ConnectionNotFound => this.ConnectionNotFound(connectionId),
                MappingWriteOutcome.LevelNotFound notFound => this.LevelNotFound(notFound.Level?.ToNumber() ?? level),
                MappingWriteOutcome.TypeMissing => this.ItemTypeMissing(),
                MappingWriteOutcome.AlreadyOnLevel already => this.ItemTypeAlreadyOnLevel(already.Type),
                MappingWriteOutcome.NotOnLevel notOnLevel => this.ItemTypeNotOnLevel(notOnLevel.Type),
                MappingWriteOutcome.ChangedMeanwhile => this.MappingChangedMeanwhile(),
                MappingWriteOutcome.ConnectorUsesNoItemTypes => this.ConnectorUsesNoItemTypes(),
                MappingWriteOutcome.LevelNotFilledByConnector notFilled => this.LevelNotFilledByConnector(notFilled.Tracker, notFilled.HighestLevel),
                MappingWriteOutcome.SameConnection => this.SameConnection(),
                MappingWriteOutcome.DifferentTrackerKind => this.DifferentTrackerKind(),
                MappingWriteOutcome.AlreadyTheSame => this.MappingAlreadyTheSame(),
                _ => throw new InvalidOperationException($"Changing the mapping of connection {connectionId} answered {outcome}, which a mapping write never answers."),
            };
    }
#pragma warning restore S6960
}
