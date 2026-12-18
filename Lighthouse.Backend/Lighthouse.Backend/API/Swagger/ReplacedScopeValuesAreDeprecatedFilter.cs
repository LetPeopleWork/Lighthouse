using Lighthouse.Backend.Models.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Lighthouse.Backend.API.Swagger
{
    /// <summary>
    /// The old Team and Portfolio kinds are still read so older clients keep working, so they cannot carry
    /// [Obsolete]; the document names them deprecated in the enum's description instead.
    /// </summary>
    public class ReplacedScopeValuesAreDeprecatedFilter : ISchemaFilter
    {
        private static readonly Dictionary<Type, string> DeprecatedValues = new()
        {
            [typeof(PermissionScopeType)] =
                "Deprecated values: Team and Portfolio. Send the unit's Level with its number; Team names only the leaf level and Portfolio only an upper level.",
            [typeof(UserRole)] =
                "Deprecated values: TeamAdmin and PortfolioAdmin. Send UnitAdmin, which is the admin of a unit on any level.",
        };

        public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
        {
            if (schema is OpenApiSchema enumSchema && DeprecatedValues.TryGetValue(context.Type, out var description))
            {
                enumSchema.Description = description;
            }
        }
    }
}
