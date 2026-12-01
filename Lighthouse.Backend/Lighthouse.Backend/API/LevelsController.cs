using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    [Authorize]
#pragma warning disable S6960 // Every route under levels, reads and writes alike, lives in this one controller so the levels API is found in one place; the rule would split the reads from the writes.
    public class LevelsController(IOrganisationStructureQuery structureQuery, ILevelAdministration levelAdministration) : ControllerBase
    {
        internal const string NotBuiltCode = "levels-not-built";

        internal const string UpgradeNoteNotFoundCode = "upgrade-note-not-found";

        internal const string LevelNameMissingCode = "level-name-missing";

        internal const string LevelNotFoundCode = "level-not-found";

        internal const string LevelChangedMeanwhileCode = "level-changed-meanwhile";

        private readonly IOrganisationStructureQuery structureQuery = structureQuery ?? throw new ArgumentNullException(nameof(structureQuery));

        private readonly ILevelAdministration levelAdministration = levelAdministration ?? throw new ArgumentNullException(nameof(levelAdministration));

        [SignedInOnly("The levels of the organisation's structure in its own words, the same for everybody and not specific to any Team or Portfolio.")]
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<LevelView>>> GetLevels(CancellationToken cancellationToken)
        {
            var read = await structureQuery.Structure(cancellationToken);
            return read switch
            {
                StructureRead.Migrated migrated => Ok(migrated.Structure.Levels),
                _ => this.RefusedWithCode(
                    StatusCodes.Status503ServiceUnavailable,
                    NotBuiltCode,
                    "The levels are not built yet.",
                    "The levels are built by a start-up step that has not run yet. Restart Lighthouse and let it start up completely; the levels are there once it has."),
            };
        }

        [HttpPut("{level}/names")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult> RenameLevel(string level, [FromBody] LevelRenameRequest request)
        {
            var outcome = await levelAdministration.Rename(level, request.ToNames());
            return outcome switch
            {
                LevelWriteOutcome.Done => NoContent(),
                LevelWriteOutcome.NameMissing missing => this.RefusedWithCode(
                    StatusCodes.Status400BadRequest,
                    LevelNameMissingCode,
                    $"Level {level} needs all four names; {string.Join(", ", missing.Fields)} {(missing.Fields.Count == 1 ? "is" : "are")} empty.",
                    $"Give {string.Join(", ", missing.Fields)} a name that is not blank and save the rename again."),
                LevelWriteOutcome.NotFound => this.RefusedWithCode(
                    StatusCodes.Status404NotFound,
                    LevelNotFoundCode,
                    $"There is no level {level} to rename.",
                    "Read the levels with GET api/latest/levels and rename one of the levels it answers, by the key in its level field."),
                LevelWriteOutcome.ChangedMeanwhile => this.RefusedWithCode(
                    StatusCodes.Status409Conflict,
                    LevelChangedMeanwhileCode,
                    $"Level {level} was not renamed, because the levels changed after they were read.",
                    "Someone else changed the levels at the same time. Read the levels again under Organization, Structure & terms, and rename the level from what is shown there."),
                _ => throw new InvalidOperationException($"Renaming level {level} answered {outcome}, which a rename never answers."),
            };
        }

        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        [HttpGet("upgrade-notes")]
        public async Task<ActionResult<UpgradeNotesView>> GetUpgradeNotes(CancellationToken cancellationToken)
            => Ok(await structureQuery.UpgradeNotes(cancellationToken));

        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        [HttpPost("upgrade-notes/dismissals")]
        public async Task<ActionResult> DismissTypeOnBothLevels([FromBody] UpgradeNoteDismissalRequest request)
        {
            var outcome = await levelAdministration.DismissTypeOnBothLevels(request.ConnectionId, request.Type);
            return outcome switch
            {
                LevelWriteOutcome.Done => NoContent(),
                _ => this.RefusedWithCode(
                    StatusCodes.Status400BadRequest,
                    UpgradeNoteNotFoundCode,
                    $"Type {request.Type} is not on both levels of connection {request.ConnectionId}, so there is no such upgrade note to dismiss.",
                    "Read the upgrade notes again under Organization, Structure & terms, and dismiss a type line that is shown there."),
            };
        }
    }
#pragma warning restore S6960
}
