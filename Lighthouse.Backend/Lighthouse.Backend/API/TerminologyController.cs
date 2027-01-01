using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    [Authorize]
    [ReplacedByGraphQl]
    public class TerminologyController(ITerminologyService terminologyService) : ControllerBase
    {
        internal const string KeyOnLevelCode = "terminology-key-on-level";

        private readonly ITerminologyService terminologyService = terminologyService ?? throw new ArgumentNullException(nameof(terminologyService));

        [SignedInOnly("The terms every screen renders, the same for everybody and not specific to any Team or Portfolio.")]
        [HttpGet("all")]
        public ActionResult<IEnumerable<TerminologyEntry>> GetAllTerminology()
        {
            var terminology = terminologyService.GetAll();
            return Ok(terminology);
        }

        [HttpPut]
        [LicenseGuard(RequirePremium =  true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult> UpdateTerminology([FromBody] IEnumerable<TerminologyEntry> terminology)
        {
            var outcome = await terminologyService.UpdateTerminology(terminology);
            return outcome switch
            {
                TerminologyUpdateOutcome.KeysNameALevel refused => this.RefusedWithCode(
                    StatusCodes.Status400BadRequest,
                    KeyOnLevelCode,
                    refused.Sentence,
                    $"Remove {string.Join(", ", refused.Keys)} from the request and send it again. Rename a level with PUT api/latest/levels/{{level}}/names, "
                    + "or under Organization, Structure & terms."),
                TerminologyUpdateOutcome.Updated => Ok(),
                TerminologyUpdateOutcome.NotPremium => StatusCode(StatusCodes.Status403Forbidden, ILicenseService.PremiumRequired),
                _ => throw new InvalidOperationException($"Updating Terminology answered {outcome}, which an update never answers."),
            };
        }
    }
}
