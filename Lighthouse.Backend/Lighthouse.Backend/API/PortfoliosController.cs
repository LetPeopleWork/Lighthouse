using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    /// <summary>Kept so the deprecated routes of the Portfolios still answer: every request is handed to the units controller.</summary>
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    public class PortfoliosController(UnitsController units) : ControllerBase
    {
        [ReplacedByUnitRoute]
        [CheckedInHandler("Returns only the Portfolios, and the Teams in them, that the caller may read.")]
        [HttpGet]
        public async Task<IEnumerable<PortfolioDto>> GetPortfolios()
            => await units.Serving(this).Upper.All();

        [HttpPost("refresh-all")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult> UpdateAllPortfolios(CancellationToken cancellationToken)
            => await units.Serving(this).Upper.RefreshAll(cancellationToken);

        [ReplacedByUnitRoute]
        [HttpPost]
        [LicenseGuard(CheckUpperUnitConstraint = true, UpperUnitLimitOverride = 0)]
        [RbacGuard(RbacGuardRequirement.CanCreatePortfolio)]
        public async Task<ActionResult<PortfolioSettingDto>> CreatePortfolio(PortfolioSettingDto portfolioSetting, CancellationToken cancellationToken = default)
            => await units.Serving(this).Upper.Create(portfolioSetting, cancellationToken);

        [ReplacedByUnitRoute]
        [HttpPost("validate")]
        [LicenseGuard(CheckUpperUnitConstraint = true)]
        [RbacGuard(RbacGuardRequirement.AnyScopedAdmin)]
        public async Task<ActionResult<object>> ValidatePortfolioSettings(PortfolioSettingDto portfolioSettingDto, CancellationToken cancellationToken = default)
            => await units.Serving(this).Upper.Validate(portfolioSettingDto, cancellationToken);
    }
}
