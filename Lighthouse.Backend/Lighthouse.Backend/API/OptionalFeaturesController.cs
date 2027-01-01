using System.Diagnostics;
using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    [ReplacedByGraphQl]
#pragma warning disable S6960 // Reading and switching are the two halves of the one settings resource this address serves.
    public class OptionalFeaturesController(
        IOptionalFeatureReader reader,
        OptionalFeatureSwitching switching) : ControllerBase
#pragma warning restore S6960
    {
        [SignedInOnly("Optional features decide what the interface shows to everybody; only a System Admin may switch them.")]
        [HttpGet]
        public ActionResult<IEnumerable<OptionalFeature>> GetAll()
        {
            var optionalFeatures = reader.GetAll();
            return Ok(optionalFeatures);
        }

        [SignedInOnly("Optional features decide what the interface shows to everybody; only a System Admin may switch them.")]
        [HttpGet("{featureKey}")]
        public ActionResult<OptionalFeature> GetOptionalFeatureByKey(string featureKey)
        {
            var feature = reader.FindByKey(featureKey);

            if (feature == null)
            {
                return NotFound();
            }

            return Ok(feature);
        }

        [HttpPost("{featureKey}")]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<OptionalFeature>> UpdateOptionalFeature(string featureKey, [FromBody] OptionalFeature updatedFeature)
        {
            var outcome = await switching.Switch(featureKey, updatedFeature.Enabled);

            return outcome switch
            {
                OptionalFeatureSwitchOutcome.Switched switched => Ok(switched.Feature),
                OptionalFeatureSwitchOutcome.NotFound => NotFound(),
                OptionalFeatureSwitchOutcome.NotPremium => StatusCode(StatusCodes.Status403Forbidden, ILicenseService.PremiumRequired),
                _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
            };
        }
    }
}
