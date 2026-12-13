using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Lighthouse.Backend.API.Swagger
{
    /// <summary>
    /// A response type is serialized with every property that carries no JsonIgnore, so a client can rely
    /// on those. Request-only types are left alone: nothing guarantees a caller sends their properties.
    /// </summary>
    public class AlwaysWrittenIsRequiredFilter : IDocumentFilter
    {
        public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
        {
            var visited = new HashSet<Type>();

            var answerTypes = context.ApiDescriptions
                .SelectMany(description => description.SupportedResponseTypes)
                .Select(responseType => responseType.Type)
                .OfType<Type>();

            foreach (var answerType in answerTypes)
            {
                MarkRequired(answerType, context.SchemaRepository, visited);
            }
        }

        private static void MarkRequired(Type type, SchemaRepository repository, ISet<Type> visited)
        {
            if (!visited.Add(type))
            {
                return;
            }

            foreach (var part in TypeArgumentsOf(type))
            {
                MarkRequired(part, repository, visited);
            }

            var properties = type
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.GetMethod is not null && property.GetIndexParameters().Length == 0)
                .ToList();

            if (TryFindObjectSchema(type, repository) is { } schema)
            {
                AddAlwaysWritten(schema, properties);
            }

            foreach (var property in properties)
            {
                MarkRequired(property.PropertyType, repository, visited);
            }
        }

        private static Type[] TypeArgumentsOf(Type type)
        {
            if (type.IsArray)
            {
                return [type.GetElementType()!];
            }

            return type.IsGenericType ? type.GetGenericArguments() : [];
        }

        private static OpenApiSchema? TryFindObjectSchema(Type type, SchemaRepository repository)
        {
            if (!repository.TryLookupByType(type, out var reference) || reference is not OpenApiSchemaReference schemaReference)
            {
                return null;
            }

            var id = schemaReference.Reference.Id;
            return id is not null && repository.Schemas.TryGetValue(id, out var schema) && schema is OpenApiSchema { Properties: not null } objectSchema
                ? objectSchema
                : null;
        }

        private static void AddAlwaysWritten(OpenApiSchema schema, IEnumerable<PropertyInfo> properties)
        {
            schema.Required ??= new HashSet<string>();
            var names = properties
                .Where(property => property.GetCustomAttribute<JsonIgnoreAttribute>() is null)
                .Select(property => property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? JsonNamingPolicy.CamelCase.ConvertName(property.Name))
                .Where(name => schema.Properties!.ContainsKey(name));

            foreach (var name in names)
            {
                schema.Required.Add(name);
            }
        }
    }
}
