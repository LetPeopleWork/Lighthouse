using System.Reflection;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Lighthouse.Backend.API.Swagger
{
    public class ReplacedRoutesAreDeprecatedFilter : IOperationFilter
    {
        private static bool IsReplaced(MethodInfo action)
            => Attribute.IsDefined(action, typeof(ReplacedByUnitRouteAttribute))
                || Attribute.IsDefined(action, typeof(ReplacedByGraphQlAttribute))
                || Attribute.IsDefined(action.DeclaringType!, typeof(ReplacedByGraphQlAttribute));

        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (context.MethodInfo is { } action && IsReplaced(action))
            {
                operation.Deprecated = true;
            }
        }
    }
}
