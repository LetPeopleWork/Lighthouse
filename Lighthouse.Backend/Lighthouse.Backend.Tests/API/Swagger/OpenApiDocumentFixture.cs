using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Swagger;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.Swagger;

namespace Lighthouse.Backend.Tests.API.Swagger
{
    /// <summary>
    /// Builds the OpenAPI document and the MVC output formatters the way the application sets them up,
    /// without starting a web host, and reads them the way a client of the document would.
    /// </summary>
    internal sealed class OpenApiDocumentFixture
    {
        private static readonly string[] TextMediaTypes = ["text/plain", "text/json"];

        private readonly JsonNode document;
        private readonly ServiceProvider applicationServices;
        private readonly ServiceProvider frameworkDefaultServices;

        private OpenApiDocumentFixture(JsonNode document, ServiceProvider applicationServices, ServiceProvider frameworkDefaultServices)
        {
            this.document = document;
            this.applicationServices = applicationServices;
            this.frameworkDefaultServices = frameworkDefaultServices;
        }

        public static OpenApiDocumentFixture Build()
        {
            var applicationServices = BuildServices(withApplicationSetUp: true);
            var frameworkDefaultServices = BuildServices(withApplicationSetUp: false);

            var swagger = applicationServices.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
            var text = swagger.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_0).GetAwaiter().GetResult();

            return new OpenApiDocumentFixture(JsonNode.Parse(text)!, applicationServices, frameworkDefaultServices);
        }

        public JsonObject? Schema(string name) => document["components"]?["schemas"]?[name] as JsonObject;

        public IReadOnlySet<string> RequiredPropertiesOf(string schemaName)
        {
            var required = Schema(schemaName)?["required"] as JsonArray;
            return required is null ? new HashSet<string>() : required.Select(item => item!.GetValue<string>()).ToHashSet();
        }

        public IReadOnlySet<string> PropertiesAnAnswerAlwaysWrites(Type answerType)
        {
            return answerType
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.GetMethod is not null && property.GetIndexParameters().Length == 0)
                .Where(property => property.GetCustomAttribute<JsonIgnoreAttribute>() is null)
                .Select(property => property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? JsonNamingPolicy.CamelCase.ConvertName(property.Name))
                .ToHashSet();
        }

        public bool PropertyAcceptsNull(string schemaName, string propertyName)
        {
            var property = Schema(schemaName)?["properties"]?[propertyName];
            return property is not null && ReachesAReferenceThroughAllOf(property) && IsMarkedNullable(property);
        }

        public bool PropertyIsMarkedNullable(string schemaName, string propertyName)
        {
            var property = Schema(schemaName)?["properties"]?[propertyName];
            return property is not null && IsMarkedNullable(property);
        }

        public IReadOnlyList<string> AnswerMediaTypes()
        {
            return Operations()
                .SelectMany(operation => (operation["responses"] as JsonObject)?.Select(response => response.Value) ?? [])
                .SelectMany(response => (response?["content"] as JsonObject)?.Select(content => content.Key) ?? [])
                .ToList();
        }

        public IReadOnlyList<string> AnswerMediaTypesThatAreText()
        {
            return AnswerMediaTypes().Where(TextMediaTypes.Contains).Distinct().Order().ToList();
        }

        public IReadOnlyList<string> RequestMediaTypesOf(string path, string method)
        {
            var content = document["paths"]?[path]?[method]?["requestBody"]?["content"] as JsonObject;
            return content is null ? [] : content.Select(entry => entry.Key).ToList();
        }

        public string? AnswerSchemaTypeOf(string path, string method, string status = "200")
        {
            var schema = document["paths"]?[path]?[method]?["responses"]?[status]?["content"]?["application/json"]?["schema"];
            return schema?["type"]?.GetValue<string>();
        }

        public IReadOnlyList<string> OutputFormatterTypes() => FormatterTypesOf(applicationServices);

        public IReadOnlyList<string> FrameworkDefaultOutputFormatterTypes() => FormatterTypesOf(frameworkDefaultServices);

        public IReadOnlyList<string> ApplicationJsonConverterTypes()
        {
            return applicationServices.GetRequiredService<IOptions<Microsoft.AspNetCore.Mvc.JsonOptions>>().Value
                .JsonSerializerOptions.Converters.Select(converter => converter.GetType().Name).ToList();
        }

        public IReadOnlyList<string> ActionsThatFixTheirAnswerMediaType()
        {
            return applicationServices.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
                .Where(action => action.FilterDescriptors.Any(descriptor => descriptor.Filter is ProducesAttribute))
                .Select(action => action.DisplayName ?? string.Empty)
                .Order()
                .ToList();
        }

        public string ContentTypeSentForVersionUpdateAnswer(string accept) => ContentTypeSentFor(true, accept);

        public string ContentTypeSentForDeliveryAnswer(string accept) => ContentTypeSentFor(new DeliveryWithLikelihoodDto(), accept);

        private string ContentTypeSentFor(object answer, string accept)
        {
            using var scope = applicationServices.CreateScope();
            var httpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
            httpContext.Request.Headers.Accept = accept;
            httpContext.Response.Body = new MemoryStream();

            new ObjectResult(answer)
                .ExecuteResultAsync(new ActionContext(httpContext, new RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()))
                .GetAwaiter().GetResult();

            return httpContext.Response.ContentType ?? string.Empty;
        }

        private IEnumerable<JsonNode> Operations()
        {
            return (document["paths"] as JsonObject)!
                .SelectMany(path => (path.Value as JsonObject)!.Select(operation => operation.Value!));
        }

        private static List<string> FormatterTypesOf(ServiceProvider services)
        {
            return services.GetRequiredService<IOptions<MvcOptions>>().Value.OutputFormatters.Select(formatter => formatter.GetType().Name).ToList();
        }

        private static bool IsMarkedNullable(JsonNode property)
        {
            return property["nullable"]?.GetValue<bool>() == true;
        }

        private static bool ReachesAReferenceThroughAllOf(JsonNode property)
        {
            return (property["allOf"] as JsonArray)?.Any(branch => branch?["$ref"] is not null) == true;
        }

        private static ServiceProvider BuildServices(bool withApplicationSetUp)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddRouting();
            var environment = new DocumentOnlyHostEnvironment();
            services.AddSingleton<IWebHostEnvironment>(environment);
            services.AddSingleton<IHostEnvironment>(environment);

            var mvc = services.AddControllers().AddApplicationPart(typeof(VersionController).Assembly);

            if (withApplicationSetUp)
            {
                mvc.AddApiDocument();
            }

            return services.BuildServiceProvider();
        }

        private sealed class DocumentOnlyHostEnvironment : IWebHostEnvironment
        {
            public string ApplicationName { get; set; } = "Lighthouse";
            public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
            public string WebRootPath { get; set; } = string.Empty;
            public string EnvironmentName { get; set; } = Environments.Development;
            public string ContentRootPath { get; set; } = string.Empty;
            public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        }
    }
}
