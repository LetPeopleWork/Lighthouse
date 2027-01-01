using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.API.Swagger;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/blackout-periods")]
    [Route("api/latest/blackout-periods")]
    [ApiController]
    [ReplacedByGraphQl]
    public class BlackoutPeriodsController(IBlackoutPeriodService blackoutPeriodService) : ControllerBase
    {
        private readonly IBlackoutPeriodService blackoutPeriodService = blackoutPeriodService ?? throw new ArgumentNullException(nameof(blackoutPeriodService));

        [SignedInOnly("The instance calendar of blackout periods, the same for everybody, which the metric charts mark; only a System Admin may change it.")]
        [HttpGet]
        public ActionResult<IEnumerable<BlackoutPeriod>> GetAll()
        {
            var periods = blackoutPeriodService.GetAll();
            return Ok(periods);
        }

        [HttpPost]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<IActionResult> Create([FromBody] BlackoutPeriodDto dto)
            => this.Answering(await blackoutPeriodService.Create(dto), created => CreatedAtAction(nameof(GetAll), new { id = created.Id }, created));

        [HttpPut("{id:int}")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<IActionResult> Update(int id, [FromBody] BlackoutPeriodDto dto)
            => this.Answering(await blackoutPeriodService.Update(id, dto), updated => Ok(updated));

        [HttpDelete("{id:int}")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<IActionResult> Delete(int id)
            => this.Answering(await blackoutPeriodService.Delete(id), _ => NoContent());
    }
}
