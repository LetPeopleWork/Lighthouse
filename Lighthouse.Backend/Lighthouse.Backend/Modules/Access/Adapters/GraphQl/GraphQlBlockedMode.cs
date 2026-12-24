using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Modules.Access.Adapters.GraphQl
{
    /// <summary>Refuses every GraphQL request while sign-in is on and no premium license covers it, as the REST addresses do.</summary>
    public class GraphQlBlockedMode(IAuthModeResolver authModeResolver) : IEndpointFilter
    {
        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            if (authModeResolver.Resolve().Mode == AuthMode.Blocked)
            {
                return Results.Text(BlockedModeRefusal.Text, statusCode: BlockedModeRefusal.StatusCode);
            }

            return await next(context);
        }
    }
}
