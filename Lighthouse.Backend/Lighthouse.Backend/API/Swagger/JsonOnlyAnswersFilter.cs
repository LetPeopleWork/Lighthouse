using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Lighthouse.Backend.API.Swagger
{
    public class JsonOnlyAnswersFilter : IDocumentFilter
    {
        private static readonly string[] TextMediaTypes = ["text/plain", "text/json"];

        public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
        {
            var answers = swaggerDoc.Paths.Values
                .Where(path => path.Operations is not null)
                .SelectMany(path => path.Operations!.Values)
                .Where(operation => operation.Responses is not null)
                .SelectMany(operation => operation.Responses!.Values)
                .Where(response => response.Content is not null);

            foreach (var answer in answers)
            {
                foreach (var mediaType in TextMediaTypes)
                {
                    answer.Content!.Remove(mediaType);
                }
            }
        }
    }
}
