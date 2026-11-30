using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
#pragma warning disable S6960 // The design keeps the per-level freshness routes on the settings controller beside the ordering routes, so it serves the two settings the Organization page edits.
    public class AppSettingsController : ControllerBase
#pragma warning restore S6960
    {
        private readonly IAppSettingService appSettingService;

        private readonly ILevelFreshnessSettings levelFreshnessSettings;

        public AppSettingsController(IAppSettingService appSettingService, ILevelFreshnessSettings levelFreshnessSettings)
        {
            this.appSettingService = appSettingService;
            this.levelFreshnessSettings = levelFreshnessSettings;
        }

        [HttpGet("DataFreshness")]
        [RbacGuard]
        public ActionResult<IEnumerable<DataFreshnessDto>> GetDataFreshness()
        {
            return Ok(appSettingService.GetTeamDataRefreshSettings());
        }

        [HttpPut("DataFreshness")]
        [RbacGuard]
        public async Task<ActionResult> UpdateDataFreshness(DataFreshnessDto freshness, CancellationToken cancellationToken)
        {
            await levelFreshnessSettings.Save(freshness.LevelId, freshness.MaxAgeMinutes, cancellationToken);
            return Ok();
        }

        [HttpGet("FeatureRefresh")]
        [RbacGuard]
        public async Task<ActionResult<RefreshSettings>> GetFeatureRefreshSettings(CancellationToken cancellationToken)
        {
            var settings = appSettingService.GetFeatureRefreshSettings();
            return Ok(settings);
        }

        [HttpPut("FeatureRefresh")]
        [RbacGuard]
        public async Task<ActionResult> UpdateFeatureRefreshSettings(RefreshSettings refreshSettings, CancellationToken cancellationToken)
        {
            await appSettingService.UpdateFeatureRefreshSettings(refreshSettings);
            return Ok();
        }

        [SignedInOnly("Every Feature list reads which ordering the instance uses to name its position column, and the list itself already shows it to every reader.")]
        [HttpGet("FeatureOrdering")]
        public ActionResult<FeatureOrderingDto> GetFeatureOrdering()
        {
            return Ok(new FeatureOrderingDto { Policy = appSettingService.GetFeatureOrderingPolicy() });
        }

        [HttpPut("FeatureOrdering")]
        [RbacGuard]
        [LicenseGuard(RequirePremium = true)]
        public async Task<ActionResult> UpdateFeatureOrdering(FeatureOrderingDto featureOrdering)
        {
            var wasApplied = await appSettingService.SetFeatureOrderingPolicy(featureOrdering.Policy);

            if (!wasApplied)
            {
                return NotFound();
            }

            return Ok();
        }

        [HttpGet("TeamRefresh")]
        [RbacGuard]
        public async Task<ActionResult<RefreshSettings>> GetTeamDataRefreshSettings(CancellationToken cancellationToken)
        {
            var settings = appSettingService.GetTeamDataRefreshSettings();
            return Ok(settings);
        }

        [HttpPut("TeamRefresh")]
        [RbacGuard]
        public async Task<ActionResult> UpdateTeamDataRefreshSettings(RefreshSettings refreshSettings, CancellationToken cancellationToken)
        {
            await appSettingService.UpdateTeamDataRefreshSettings(refreshSettings);
            return Ok();
        }
    }
}