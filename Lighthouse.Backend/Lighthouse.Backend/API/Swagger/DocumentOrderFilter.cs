using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Lighthouse.Backend.API.Swagger
{
    public class DocumentOrderFilter : IDocumentFilter
    {
        public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
        {
            Reorder(swaggerDoc.Paths);

            if (swaggerDoc.Components?.Schemas is { } schemas)
            {
                Reorder(schemas);
            }

            if (swaggerDoc.Tags is { Count: > 0 } tags)
            {
                var sorted = tags.OrderBy(tag => tag.Name, StringComparer.Ordinal).ToList();
                tags.Clear();
                foreach (var tag in sorted)
                {
                    tags.Add(tag);
                }
            }

            foreach (var pathItem in swaggerDoc.Paths.Values)
            {
                SortParameters(pathItem.Parameters);

                foreach (var operation in pathItem.Operations?.Values.AsEnumerable() ?? [])
                {
                    SortParameters(operation.Parameters);
                }
            }
        }

        private static void Reorder<TValue>(IDictionary<string, TValue> entries)
        {
            var sorted = entries.OrderBy(entry => entry.Key, StringComparer.Ordinal).ToList();
            entries.Clear();
            foreach (var entry in sorted)
            {
                entries.Add(entry.Key, entry.Value);
            }
        }

        private static void SortParameters(IList<IOpenApiParameter>? parameters)
        {
            if (parameters is not { Count: > 1 })
            {
                return;
            }

            var sorted = parameters
                .OrderBy(parameter => parameter.In?.ToString(), StringComparer.Ordinal)
                .ThenBy(parameter => parameter.Name, StringComparer.Ordinal)
                .ToList();
            parameters.Clear();
            foreach (var parameter in sorted)
            {
                parameters.Add(parameter);
            }
        }
    }
}
