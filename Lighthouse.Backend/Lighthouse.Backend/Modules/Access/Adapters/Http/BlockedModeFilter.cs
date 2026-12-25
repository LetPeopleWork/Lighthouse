using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Access.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Lighthouse.Backend.Modules.Access.Adapters.Http
{
    public class BlockedModeFilter : IAsyncActionFilter
    {
        private static readonly HashSet<string> BlockedModeAllowedPaths =
        [
            "/api/latest/auth",
            "/api/latest/license",
            "/api/latest/version/current",
        ];

        private readonly IAuthModeResolver authModeResolver;
        private readonly ILogger<BlockedModeFilter> logger;

        public BlockedModeFilter(IAuthModeResolver authModeResolver, ILogger<BlockedModeFilter> logger)
        {
            this.authModeResolver = authModeResolver;
            this.logger = logger;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var status = authModeResolver.Resolve();

            if (status.Mode == AuthMode.Blocked)
            {
                var path = context.HttpContext.Request.Path.Value ?? string.Empty;

                var isAllowed = BlockedModeAllowedPaths.Any(
                    allowedPath => path.StartsWith(allowedPath, StringComparison.OrdinalIgnoreCase));

                if (!isAllowed)
                {
                    logger.LogDebug("Blocked-mode access denied for path: {Path}", path);
                    context.Result = new ObjectResult(BlockedModeRefusal.Text)
                    {
                        StatusCode = BlockedModeRefusal.StatusCode,
                    };
                    return;
                }
            }

            await next();
        }
    }
}
