using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Lighthouse.Backend.API.Swagger
{
    public class DateOnlyQueryParameterFilter : IOperationFilter
    {
        private static bool IsDayName(string name)
        {
            return name.EndsWith("Date", StringComparison.Ordinal) || name == "date";
        }

        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var dateParameters = context.ApiDescription.ParameterDescriptions
                .Where(description => description.Source.Id == "Query"
                    && IsDayName(description.Name)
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
