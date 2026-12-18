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
    public class PortfolioReportsController(IReportQueries queries, IReportCommands commands) : ReportsControllerBase(queries, commands)
    {
        [HttpGet("templates")]
        public ActionResult<ReportTemplatesRead> GetTemplates(int portfolioId) => TemplatesOf(ReportOwner.UpperUnit(portfolioId));

        [HttpGet]
        public ActionResult<ReportList> GetReports(int portfolioId) => ReportsOf(ReportOwner.UpperUnit(portfolioId));

        [HttpGet("{reportId:int}")]
        public ActionResult<ReportRead> GetReport(int portfolioId, int reportId) => ReportOf(ReportOwner.UpperUnit(portfolioId), reportId);

        [HttpPost]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        public Task<ActionResult<ReportRead>> CreateReport(int portfolioId, [FromBody] NewReportRequest request) => Create(ReportOwner.UpperUnit(portfolioId), request);

        [HttpPut("{reportId:int}")]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        public Task<ActionResult<ReportRead>> EditReport(int portfolioId, int reportId, [FromBody] ReportEditRequest request) => Edit(ReportOwner.UpperUnit(portfolioId), reportId, request);

        [HttpDelete("{reportId:int}")]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        public Task<IActionResult> DeleteReport(int portfolioId, int reportId) => Delete(ReportOwner.UpperUnit(portfolioId), reportId);
    }
}
