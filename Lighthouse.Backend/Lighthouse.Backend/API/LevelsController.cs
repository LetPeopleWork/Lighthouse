using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Models;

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

        internal const string LevelsChangedMeanwhileDetail = "Someone changed the levels meanwhile. Load them again and retry.";

        internal const string LevelHoldsUnitsCode = "level-holds-units";

        internal const string LevelExistsCode = "level-exists";

        internal const string LeafLevelCannotBeRemovedCode = "leaf-level-cannot-be-removed";

        internal const string LevelNeedsPremiumCode = "level-needs-premium";

        private readonly IOrganisationStructureQuery structureQuery = structureQuery ?? throw new ArgumentNullException(nameof(structureQuery));

        private readonly ILevelAdministration levelAdministration = levelAdministration ?? throw new ArgumentNullException(nameof(levelAdministration));

        [SignedInOnly("The levels of the organisation's structure in its own words, the same for everybody and not specific to any Team or Portfolio.")]
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<LevelDto>>> GetLevels(CancellationToken cancellationToken)
        {
            var levels = await LevelsHeld(cancellationToken);
            return levels is null ? NotBuilt() : Ok(levels.Select(LevelDto.From).ToList());
        }

        [HttpDelete("{level:int}")]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult> RemoveLevel(int level, CancellationToken cancellationToken)
        {
            var levels = await LevelsHeld(cancellationToken);
            if (levels is null)
            {
                return NotBuilt();
            }

            var leaf = levels.MinBy(held => held.Ordinal)!;
            var key = LevelId.FromNumber(level);
            if (key == leaf.Level)
            {
                return this.RefusedWithCode(
                    StatusCodes.Status400BadRequest,
                    LeafLevelCannotBeRemovedCode,
                    $"Level {level} cannot be removed.",
                    "The level where the work is done cannot be removed.");
            }

            if (!levels.Any(held => held != leaf && held.Level == key))
            {
                return NoLevelAboveToRemove(leaf);
            }

            var outcome = await levelAdministration.RemoveLevelAbove();
            return outcome switch
            {
                LevelWriteOutcome.Done => NoContent(),
                LevelWriteOutcome.NotFound => NoLevelAboveToRemove(leaf),
                LevelWriteOutcome.StillHoldsUnits holding => this.RefusedWithCode(
                    StatusCodes.Status409Conflict,
                    LevelHoldsUnitsCode,
                    $"Level {level} still holds units.",
                    $"Delete the {holding.Count} {holding.UnitPlural} first to remove this level."),
                LevelWriteOutcome.ChangedMeanwhile => LevelsChangedMeanwhile(),
                _ => throw new InvalidOperationException($"Removing level {level} answered {outcome}, which a removal never answers."),
            };
        }

        [HttpPost]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<LevelDto>> AddLevel(CancellationToken cancellationToken)
        {
            var levels = await LevelsHeld(cancellationToken);
            if (levels is null)
            {
                return NotBuilt();
            }

            var leaf = levels.MinBy(held => held.Ordinal)!;
            var outcome = await levelAdministration.AddLevelAbove();
            return outcome switch
            {
                LevelWriteOutcome.Done => await TheAddedLevel(leaf, cancellationToken),
                LevelWriteOutcome.NotFound => this.RefusedWithCode(
                    StatusCodes.Status404NotFound,
                    LevelNotFoundCode,
                    $"There is no level {leaf.UnitPlural} to add a level above.",
                    "Read the levels with GET api/latest/levels; a level is added above the level where the work is done."),
                LevelWriteOutcome.AlreadyThere => this.RefusedWithCode(
                    StatusCodes.Status409Conflict,
                    LevelExistsCode,
                    "The level was not added.",
                    $"The level above {leaf.UnitPlural} exists already."),
                LevelWriteOutcome.NeedsPremium => this.RefusedWithCode(
                    StatusCodes.Status403Forbidden,
                    LevelNeedsPremiumCode,
                    "The level was not added.",
                    "More than two levels need a Premium license. Add a Premium license under Settings, then add the level again."),
                LevelWriteOutcome.ChangedMeanwhile => LevelsChangedMeanwhile(),
                _ => throw new InvalidOperationException($"Adding a level answered {outcome}, which an add never answers."),
            };
        }

        [HttpPut("{level:int}/names")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult> RenameLevel(int level, [FromBody] LevelRenameRequest request)
        {
            var outcome = await levelAdministration.Rename(LevelId.FromNumber(level), request.ToNames());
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
                    "Read the levels with GET api/latest/levels and rename one of the levels it answers, by the number in its level field."),
                LevelWriteOutcome.ChangedMeanwhile => this.RefusedWithCode(
                    StatusCodes.Status409Conflict,
                    LevelChangedMeanwhileCode,
                    $"Level {level} was not renamed, because the levels changed after they were read.",
                    "Someone else changed the levels at the same time. Read the levels again under Organization, Structure & terms, and rename the level from what is shown there."),
                _ => throw new InvalidOperationException($"Renaming level {level} answered {outcome}, which a rename never answers."),
            };
        }

        private async Task<IReadOnlyList<LevelView>?> LevelsHeld(CancellationToken cancellationToken)
            => await structureQuery.Structure(cancellationToken) is StructureRead.Migrated migrated ? migrated.Structure.Levels : null;

        private async Task<ActionResult<LevelDto>> TheAddedLevel(LevelView leaf, CancellationToken cancellationToken)
        {
            var added = (await LevelsHeld(cancellationToken))?.FirstOrDefault(held => held.Ordinal > leaf.Ordinal)
                ?? throw new InvalidOperationException("Adding a level answered Done, but the levels read holds no level above the one where the work is done.");
            return CreatedAtAction(nameof(GetLevels), LevelDto.From(added));
        }

        private ObjectResult NotBuilt()
            => this.RefusedWithCode(
                StatusCodes.Status503ServiceUnavailable,
                NotBuiltCode,
                "The levels are not built yet.",
                "The levels are built by a start-up step that has not run yet. Restart Lighthouse and let it start up completely; the levels are there once it has.");

        private ObjectResult NoLevelAboveToRemove(LevelView leaf)
            => this.RefusedWithCode(
                StatusCodes.Status404NotFound,
                LevelNotFoundCode,
                "The level was not removed.",
                $"There is no level above {leaf.UnitPlural} to remove.");

        private ObjectResult LevelsChangedMeanwhile()
            => this.RefusedWithCode(
                StatusCodes.Status409Conflict,
                LevelChangedMeanwhileCode,
                "The levels were not changed.",
                LevelsChangedMeanwhileDetail);

        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        [HttpGet("upgrade-notes")]
        public async Task<ActionResult<UpgradeNotesDto>> GetUpgradeNotes(CancellationToken cancellationToken)
            => Ok(UpgradeNotesDto.From(await structureQuery.UpgradeNotes(cancellationToken)));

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
