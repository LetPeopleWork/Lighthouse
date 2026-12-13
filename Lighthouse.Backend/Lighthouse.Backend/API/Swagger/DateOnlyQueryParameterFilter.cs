using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Lighthouse.Backend.API.Swagger
{
    public class DateOnlyQueryParameterFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var dateParameters = context.ApiDescription.ParameterDescriptions
                .Where(description => description.Source.Id == "Query"
                    && description.Name.EndsWith("Date", StringComparison.Ordinal)
                    && (description.Type == typeof(DateTime) || description.Type == typeof(DateTime?)))
                .Select(description => description.Name)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
            {
                if (parameter.Name is not null && dateParameters.Contains(parameter.Name) && parameter.Schema is OpenApiSchema schema)
                {
                    schema.Format = "date";
                }
            }
        }
    }
}
