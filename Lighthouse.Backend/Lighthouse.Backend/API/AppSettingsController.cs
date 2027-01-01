using System.Diagnostics;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    [ReplacedByGraphQl]
#pragma warning disable S6960 // The freshness values and the Feature ordering are the two settings the Refresh and ordering tab edits, so one controller serves that tab.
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
        public async Task<ActionResult<IEnumerable<DataFreshnessDto>>> GetDataFreshness(CancellationToken cancellationToken)
        {
            var values = await levelFreshnessSettings.All(cancellationToken);
            return Ok(values.Select(value => new DataFreshnessDto { LevelId = value.Key.ToNumber(), MaxAgeMinutes = value.Value }).ToList());
        }

        [HttpPut("DataFreshness")]
        [RbacGuard]
        public async Task<ActionResult> UpdateDataFreshness(DataFreshnessDto freshness, CancellationToken cancellationToken)
        {
            var outcome = await levelFreshnessSettings.Save(LevelId.FromNumber(freshness.LevelId), freshness.MaxAgeMinutes, cancellationToken);
            return outcome switch
            {
                FreshnessSaveOutcome.Saved => Ok(),
                FreshnessSaveOutcome.ValueRefused refused => BadRequest(refused.Sentence),
                FreshnessSaveOutcome.LevelNotFound notFound => BadRequest($"{notFound.Sentence}, as GET api/latest/appsettings/DataFreshness lists them."),
                _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
            };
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
    }
}