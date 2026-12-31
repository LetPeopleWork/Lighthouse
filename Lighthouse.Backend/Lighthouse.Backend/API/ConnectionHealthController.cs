using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
#pragma warning disable S6960 // Showing the health and checking a connection are one resource under one route and one permission; the rule reads the two ports as two jobs.
    /// <summary>
    /// Connection health names every connection on the instance and says what is wrong with it, which
    /// is the same instance-wide operational detail the refresh log and the log file already decided
    /// is administrator-only.
    /// </summary>
    [Route("api/latest/connectionhealth")]
    [ApiController]
    [Authorize]
    [RbacGuard(RbacGuardRequirement.SystemAdmin)]
    [ReplacedByGraphQl]
    public sealed class ConnectionHealthController : ControllerBase
    {
        private readonly IConnectionHealthQuery healthQuery;
        private readonly IConnectionHealthCheck healthCheck;

        public ConnectionHealthController(IConnectionHealthQuery healthQuery, IConnectionHealthCheck healthCheck)
        {
            this.healthQuery = healthQuery ?? throw new ArgumentNullException(nameof(healthQuery));
            this.healthCheck = healthCheck ?? throw new ArgumentNullException(nameof(healthCheck));
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ConnectionHealthDto>>> GetHealth()
        {
            return Ok(await healthQuery.GetHealthAsync());
        }

        [HttpPost("{connectionId}/test")]
        public async Task<ActionResult<ConnectionHealthDto>> TestConnection(int connectionId)
        {
            var verdict = await healthCheck.TestConnectionAsync(connectionId);

            return verdict == null ? NotFound() : Ok(verdict);
        }
    }
#pragma warning restore S6960
}
