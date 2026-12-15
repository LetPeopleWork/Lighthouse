using System.Text.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    /// <summary>
    /// The units of one level: listed and created through the level in the address. The old Team and Portfolio collection
    /// controllers hand their requests to <see cref="Leaf"/> and <see cref="Upper"/> and answer as they always did.
    /// </summary>
    [Route("api/v1/levels/{levelId:int}/units")]
    [Route("api/latest/levels/{levelId:int}/units")]
    [ApiController]
    public class UnitsController(
        LeafUnitCollectionEndpoints leaf,
        UpperUnitCollectionEndpoints upper,
        SettingBodies settingBodies)
        : ControllerBase
    {
        /// <summary>The routes of the leaf units as a collection, answering the request this controller was given.</summary>
        public LeafUnitCollectionEndpoints Leaf => leaf.Serving(this);

        /// <summary>The routes of the upper units as a collection, answering the request this controller was given.</summary>
        public UpperUnitCollectionEndpoints Upper => upper.Serving(this);

        [CheckedInHandler("Returns only the units of the level that the caller may read.")]
        [ProducesResponseType<IEnumerable<TeamDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<IEnumerable<PortfolioDto>>(StatusCodes.Status200OK)]
        [HttpGet]
        public async Task<IActionResult> All(int levelId)
        {
            var level = LevelId.FromNumber(levelId);
            if (level == LevelId.Team)
            {
                return Ok(await Leaf.All());
            }

            return await Upper.All(level) is { } units ? Ok(units) : NotFound();
        }

        [ProducesResponseType<TeamSettingDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<PortfolioSettingDto>(StatusCodes.Status200OK)]
        [HttpPost]
        [LicenseGuard(LevelRouteKey = "levelId", TeamLimitOverride = 2, PortfolioLimitOverride = 0)]
        [RbacGuard(RbacGuardRequirement.CanCreateTeam, LevelRouteKey = "levelId")]
        public async Task<IActionResult> Create(int levelId, [FromBody, ModelBinder(typeof(UnitSettingBinder))] JsonElement setting, CancellationToken cancellationToken)
        {
            var level = LevelId.FromNumber(levelId);
            if (setting.ValueKind == JsonValueKind.Undefined)
            {
                // The binder reads a body only for a level the organization holds.
                return NotFound();
            }

            if (level == LevelId.Team)
            {
                return (await Leaf.Create(settingBodies.Read<TeamSettingDto>(setting), cancellationToken)).AsAnswer();
            }

            return (await Upper.Create(level, settingBodies.Read<PortfolioSettingDto>(setting), cancellationToken)).AsAnswer();
        }

        /// <summary>Checks a unit's settings as they would be created on the level in the address, saving nothing.</summary>
        [ProducesResponseType<ConnectionValidationResult>(StatusCodes.Status200OK)]
        [HttpPost("validate")]
        [LicenseGuard(LevelRouteKey = "levelId")]
        [RbacGuard(RbacGuardRequirement.AnyScopedAdmin, LevelRouteKey = "levelId")]
        public async Task<IActionResult> Validate(int levelId, [FromBody, ModelBinder(typeof(UnitSettingBinder))] JsonElement setting, CancellationToken cancellationToken)
        {
            var level = LevelId.FromNumber(levelId);
            if (setting.ValueKind == JsonValueKind.Undefined)
            {
                return NotFound();
            }

            if (level == LevelId.Team)
            {
                return (await Leaf.Validate(settingBodies.Read<TeamSettingDto>(setting), cancellationToken)).AsAnswer();
            }

            return (await Upper.Validate(level, settingBodies.Read<PortfolioSettingDto>(setting), cancellationToken)).AsAnswer();
        }
    }
}
