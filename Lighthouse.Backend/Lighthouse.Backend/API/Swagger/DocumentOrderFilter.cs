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

            var visited = new HashSet<OpenApiSchema>(ReferenceEqualityComparer.Instance);

            foreach (var schema in swaggerDoc.Components?.Schemas?.Values ?? [])
            {
                SortProperties(schema, visited);
            }

            foreach (var pathItem in swaggerDoc.Paths.Values)
            {
                SortParameters(pathItem.Parameters, visited);

                foreach (var operation in pathItem.Operations?.Values.AsEnumerable() ?? [])
                {
                    SortParameters(operation.Parameters, visited);
                    SortContent(operation.RequestBody?.Content, visited);

                    foreach (var response in operation.Responses?.Values.AsEnumerable() ?? [])
                    {
                        SortContent(response.Content, visited);
                    }
                }
            }
        }

        private static void SortContent(IDictionary<string, IOpenApiMediaType>? content, HashSet<OpenApiSchema> visited)
        {
            foreach (var mediaType in content?.Values ?? [])
            {
                SortProperties(mediaType.Schema, visited);
            }
        }

        private static void SortProperties(IOpenApiSchema? candidate, HashSet<OpenApiSchema> visited)
        {
            if (candidate is not OpenApiSchema schema || !visited.Add(schema))
            {
                return;
            }

            if (schema.Properties is { Count: > 1 } properties)
            {
                Reorder(properties);
            }

            if (schema.Required is { Count: > 1 } required)
            {
                schema.Required = new SortedSet<string>(required, StringComparer.Ordinal);
            }

            foreach (var property in schema.Properties?.Values ?? [])
            {
                SortProperties(property, visited);
            }

            SortProperties(schema.Items, visited);
            SortProperties(schema.AdditionalProperties, visited);

            foreach (var part in (schema.AllOf ?? []).Concat(schema.OneOf ?? []).Concat(schema.AnyOf ?? []))
            {
                SortProperties(part, visited);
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

        private static void SortParameters(IList<IOpenApiParameter>? parameters, HashSet<OpenApiSchema> visited)
        {
            foreach (var parameter in parameters ?? [])
            {
                SortProperties(parameter.Schema, visited);
            }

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
