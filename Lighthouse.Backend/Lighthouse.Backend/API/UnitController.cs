using System.Text.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    /// <summary>
    /// One unit on any level, read and changed through its level and its number. The old Team and Portfolio controllers hand
    /// their requests to <see cref="Leaf"/> and <see cref="Upper"/> and answer as they always did; a number nobody has is
    /// a 404 here on every operation, where those routes keep the answer they gave.
    /// </summary>
    // S6960 reads the services the leaf and upper endpoints and the items list are handed as separate jobs. The route is one:
    // a unit of any level, and splitting it would give one address a second controller and its guards a second place to drift.
#pragma warning disable S6960
    [Route("api/v1/levels/{levelId:int}/units/{unitId:int}")]
    [Route("api/latest/levels/{levelId:int}/units/{unitId:int}")]
    [ApiController]
    public class UnitController(
        LeafUnitEndpoints leaf,
        UpperUnitEndpoints upper,
        IUnitReader unitReader,
        SettingBodies settingBodies,
        IFeatureListService featureListService,
        FeatureListRows rows)
        : ControllerBase
    {
        /// <summary>The leaf unit routes, answering the request this controller was given.</summary>
        public LeafUnitEndpoints Leaf => leaf.Serving(this);

        /// <summary>The upper unit routes, answering the request this controller was given.</summary>
        public UpperUnitEndpoints Upper => upper.Serving(this);

        [ProducesResponseType<TeamDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<PortfolioDto>(StatusCodes.Status200OK)]
        [HttpGet]
        [RbacGuard(RbacGuardRequirement.TeamRead, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
        public Task<IActionResult> Get(int levelId, int unitId)
            => UpperUnitWhereTheUnitIs(levelId, unitId, () => AtLevel(levelId,
                async leafUnits => (await leafUnits.Get(unitId)).AsAnswer(),
                async upperUnits => (await upperUnits.Get(unitId)).AsAnswer()));

        [ProducesResponseType<TeamSettingDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<PortfolioSettingDto>(StatusCodes.Status200OK)]
        [HttpGet("settings")]
        [RbacGuard(RbacGuardRequirement.TeamRead, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
        public Task<IActionResult> Settings(int levelId, int unitId)
            => UpperUnitWhereTheUnitIs(levelId, unitId, () => AtLevel(levelId,
                async leafUnits => (await leafUnits.Settings(unitId)).AsAnswer(),
                async upperUnits => (await upperUnits.Settings(unitId)).AsAnswer()));

        [HttpGet("items")]
        [RbacGuard(RbacGuardRequirement.TeamRead, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
        public async Task<ActionResult<FeatureListDto>> Items(int levelId, int unitId)
        {
            var level = LevelId.FromNumber(levelId);
            if (level == LevelId.Team && featureListService.LeafUnitExists(unitId))
            {
                return Ok(await rows.Of(await featureListService.ForLeafUnitAsync(User, unitId, HttpContext.RequestAborted)));
            }

            if (level.IsUpper && unitReader.Exists(new UnitId(level, unitId)))
            {
                return Ok(await rows.Of(await featureListService.ForUpperUnitAsync(User, unitId, HttpContext.RequestAborted)));
            }

            return NotFound();
        }

        [HttpGet("size")]
        [RbacGuard(RbacGuardRequirement.TeamRead, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
        public ActionResult<PortfolioSizeDto> Size(int levelId, int unitId)
        {
            var level = LevelId.FromNumber(levelId);
            return level.IsUpper ? Upper.Size(new UnitId(level, unitId)) : NotFound();
        }

        [HttpPost("refresh")]
        [LicenseGuard(LevelRouteKey = "levelId")]
        [RbacGuard(RbacGuardRequirement.TeamWrite, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
        public Task<IActionResult> Refresh(int levelId, int unitId, CancellationToken cancellationToken)
            => WhereTheUnitIs(levelId, unitId, () => AtLevel(levelId,
                async leafUnits => await leafUnits.Refresh(unitId, cancellationToken),
                async upperUnits => await upperUnits.Refresh(new UnitId(LevelId.FromNumber(levelId), unitId), cancellationToken)));

        [ProducesResponseType<TeamSettingDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<PortfolioSettingDto>(StatusCodes.Status200OK)]
        [HttpPut]
        [LicenseGuard(LevelRouteKey = "levelId")]
        [RbacGuard(RbacGuardRequirement.TeamWrite, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
        public Task<IActionResult> Save(int levelId, int unitId, [FromBody, ModelBinder(typeof(UnitSettingBinder))] JsonElement setting)
            => UpperUnitWhereTheUnitIs(levelId, unitId, () => AtLevel(levelId,
                async leafUnits => (await leafUnits.Save(unitId, settingBodies.Read<TeamSettingDto>(setting))).AsAnswer(),
                async upperUnits => (await upperUnits.Save(unitId, settingBodies.Read<PortfolioSettingDto>(setting))).AsAnswer()));

        [HttpDelete]
        [RbacGuard(RbacGuardRequirement.CanDeleteUnit)]
        public Task<IActionResult> Delete(int levelId, int unitId, CancellationToken cancellationToken)
            => WhereTheUnitIs(levelId, unitId, () => AtLevel(levelId,
                async leafUnits => await leafUnits.Delete(unitId, cancellationToken),
                async upperUnits => await upperUnits.Delete(new UnitId(LevelId.FromNumber(levelId), unitId))));

        private async Task<IActionResult> WhereTheUnitIs(int levelId, int unitId, Func<Task<IActionResult>> answer)
            => unitReader.Exists(new UnitId(LevelId.FromNumber(levelId), unitId)) ? await answer() : NotFound();

        // The leaf units answer a missing unit as they always did; an upper unit is read by its number alone, so its level
        // is checked first, and a number held on another level is not found here.
        private Task<IActionResult> UpperUnitWhereTheUnitIs(int levelId, int unitId, Func<Task<IActionResult>> answer)
            => LevelId.FromNumber(levelId).IsUpper ? WhereTheUnitIs(levelId, unitId, answer) : answer();

        private Task<IActionResult> AtLevel(int levelId, Func<LeafUnitEndpoints, Task<IActionResult>> leafAnswer, Func<UpperUnitEndpoints, Task<IActionResult>> upperAnswer)
        {
            var level = LevelId.FromNumber(levelId);
            if (level == LevelId.Team)
            {
                return leafAnswer(Leaf);
            }

            return level.IsUpper ? upperAnswer(Upper) : Task.FromResult<IActionResult>(NotFound());
        }
    }
#pragma warning restore S6960
}
