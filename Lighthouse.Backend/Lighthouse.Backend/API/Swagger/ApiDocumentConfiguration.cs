using System.Text.Json.Serialization;

namespace Lighthouse.Backend.API.Swagger
{
    public static class ApiDocumentConfiguration
    {
        public static IMvcBuilder AddApiDocument(this IMvcBuilder mvcBuilder)
        {
            mvcBuilder.AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                options.JsonSerializerOptions.Converters.Add(new JsonConverters.UtcDateTimeConverter());
            });

            mvcBuilder.Services.AddEndpointsApiExplorer();
            mvcBuilder.Services.AddSwaggerGen(c =>
            {
                c.SupportNonNullableReferenceTypes();
                c.UseAllOfToExtendReferenceSchemas();
                c.OperationFilter<DateOnlyQueryParameterFilter>();
                c.OperationFilter<ReplacedRoutesAreDeprecatedFilter>();
                c.SchemaFilter<ReplacedScopeValuesAreDeprecatedFilter>();
                c.DocumentFilter<LatestRouteFilter>();
                c.DocumentFilter<AlwaysWrittenIsRequiredFilter>();
                c.DocumentFilter<JsonOnlyAnswersFilter>();
                c.DocumentFilter<DocumentOrderFilter>();
            });

            return mvcBuilder;
        }
    }
}
