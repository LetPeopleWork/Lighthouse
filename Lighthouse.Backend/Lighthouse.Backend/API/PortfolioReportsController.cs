using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO.Reports;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/portfolios/{portfolioId:int}/reports")]
    [Route("api/latest/portfolios/{portfolioId:int}/reports")]
    [ApiController]
    [RbacGuard(RbacGuardRequirement.PortfolioRead, ScopeIdRouteKey = "portfolioId")]
    public class PortfolioReportsController(IReportQueries queries, IReportCommands commands, IReportOwnerLookup owners) : ReportsControllerBase(queries, commands)
    {
        [ReplacedByUnitRoute]
        [HttpGet("templates")]
        public ActionResult<ReportTemplatesRead> GetTemplates(int portfolioId) => TemplatesOf(owners.UpperUnitNumbered(portfolioId));

        [ReplacedByUnitRoute]
        [HttpGet]
        public ActionResult<ReportList> GetReports(int portfolioId) => ReportsOf(owners.UpperUnitNumbered(portfolioId));

        [ReplacedByUnitRoute]
        [HttpGet("{reportId:int}")]
        public ActionResult<ReportRead> GetReport(int portfolioId, int reportId) => ReportOf(owners.UpperUnitNumbered(portfolioId), reportId);

        [ReplacedByUnitRoute]
        [HttpPost]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        public Task<ActionResult<ReportRead>> CreateReport(int portfolioId, [FromBody] NewReportRequest request) => Create(owners.UpperUnitNumbered(portfolioId), request);

        [ReplacedByUnitRoute]
        [HttpPut("{reportId:int}")]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        public Task<ActionResult<ReportRead>> EditReport(int portfolioId, int reportId, [FromBody] ReportEditRequest request) => Edit(owners.UpperUnitNumbered(portfolioId), reportId, request);

        [ReplacedByUnitRoute]
        [HttpDelete("{reportId:int}")]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        public Task<IActionResult> DeleteReport(int portfolioId, int reportId) => Delete(owners.UpperUnitNumbered(portfolioId), reportId);
    }
}
