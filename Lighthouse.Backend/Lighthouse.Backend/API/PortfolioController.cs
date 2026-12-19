using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    /// <summary>Kept so the deprecated routes of a Portfolio still answer: every request is handed to the unit controller.</summary>
    [Route("api/v1/portfolios/{portfolioId:int}")]
    [Route("api/latest/portfolios/{portfolioId:int}")]
    [ApiController]
    public class PortfolioController(UnitController units) : ControllerBase
    {
        [ReplacedByUnitRoute]
        [HttpGet]
        [RbacGuard(RbacGuardRequirement.PortfolioRead, ScopeIdRouteKey = "portfolioId")]
        public async Task<ActionResult<PortfolioDto>> Get(int portfolioId)
            => await units.Serving(this).Upper.Get(portfolioId);

        [ReplacedByUnitRoute]
        [HttpPost("refresh")]
        [LicenseGuard(CheckUpperUnitConstraint = true, UnitIdRouteKey = "portfolioId")]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        public async Task<ActionResult> UpdateFeaturesForPortfolio(int portfolioId, CancellationToken cancellationToken)
            => await units.Serving(this).Upper.Refresh(portfolioId, cancellationToken);

        [ReplacedByUnitRoute]
        [HttpDelete]
        [RbacGuard(RbacGuardRequirement.CanDeleteUnit)]
        public async Task<IActionResult> DeletePortfolio(int portfolioId)
            => await units.Serving(this).Upper.Delete(portfolioId);

        [ReplacedByUnitRoute]
        [HttpPut]
        [LicenseGuard(CheckUpperUnitConstraint = true, UnitIdRouteKey = "portfolioId")]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        public async Task<ActionResult<PortfolioSettingDto>> UpdatePortfolio(int portfolioId, PortfolioSettingDto portfolioSetting)
            => await units.Serving(this).Upper.Save(portfolioId, portfolioSetting);

        [ReplacedByUnitRoute]
        [HttpGet("settings")]
        [RbacGuard(RbacGuardRequirement.PortfolioRead, ScopeIdRouteKey = "portfolioId")]
        public async Task<ActionResult<PortfolioSettingDto>> GetPortfolioSettings(int portfolioId)
            => await units.Serving(this).Upper.Settings(portfolioId);

        [HttpGet("size")]
        [RbacGuard(RbacGuardRequirement.PortfolioRead, ScopeIdRouteKey = "portfolioId")]
        public ActionResult<PortfolioSizeDto> GetPortfolioSize(int portfolioId)
            => units.Serving(this).Upper.Size(UnitId.ForPortfolio(portfolioId));
    }
}
