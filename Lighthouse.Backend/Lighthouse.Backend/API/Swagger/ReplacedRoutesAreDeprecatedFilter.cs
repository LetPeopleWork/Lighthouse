using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Lighthouse.Backend.API.Swagger
{
    public class ReplacedRoutesAreDeprecatedFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (context.MethodInfo is { } action && (Attribute.IsDefined(action, typeof(ReplacedByUnitRouteAttribute)) || Attribute.IsDefined(action, typeof(ReplacedByGraphQlAttribute))))
            {
                operation.Deprecated = true;
            }
        }
    }
}
