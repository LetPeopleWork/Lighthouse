using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/recurring-blackout-rules")]
    [Route("api/latest/recurring-blackout-rules")]
    [ApiController]
    [ReplacedByGraphQl]
    public class RecurringBlackoutRulesController(IRecurringBlackoutRuleService recurringBlackoutRuleService) : ControllerBase
    {
        private readonly IRecurringBlackoutRuleService recurringBlackoutRuleService = recurringBlackoutRuleService ?? throw new ArgumentNullException(nameof(recurringBlackoutRuleService));

        [SignedInOnly("The instance calendar of recurring blackout rules, the same for everybody and not specific to any Team or Portfolio; only a System Admin may change them.")]
        [HttpGet]
        public ActionResult<IEnumerable<RecurringBlackoutRuleDto>> GetAll()
        {
            var rules = recurringBlackoutRuleService.GetAll();
            return Ok(rules);
        }

        [HttpPost]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<IActionResult> Create([FromBody] RecurringBlackoutRuleDto dto)
            => this.Answering(await recurringBlackoutRuleService.Create(dto), created => CreatedAtAction(nameof(GetAll), new { id = created.Id }, created));

        [HttpPut("{id:int}")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<IActionResult> Update(int id, [FromBody] RecurringBlackoutRuleDto dto)
            => this.Answering(await recurringBlackoutRuleService.Update(id, dto), updated => Ok(updated));

        [HttpDelete("{id:int}")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<IActionResult> Delete(int id)
            => this.Answering(await recurringBlackoutRuleService.Delete(id), _ => NoContent());
    }
}
