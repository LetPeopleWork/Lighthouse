using System.Text.Json;
using HotChocolate.Execution;
using HotChocolate.Transport.Formatters;

namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>
    /// The one address of the GraphQL API. It takes a posted JSON body only: a browser asks before it sends one to another
    /// site, which it does not do for a link, a form or plain text.
    /// </summary>
    public static class GraphQlEndpoint
    {
        private const string Address = "/api/graphql";

        private static readonly JsonResultFormatter Formatter = new();

        // Handed over as a plain delegate, because an endpoint filter does not run in front of a request delegate.
        public static RouteHandlerBuilder MapGraphQlApi(this IEndpointRouteBuilder endpoints)
            => endpoints.MapPost(Address, (Delegate)Answer).ExcludeFromDescription();

        private static async Task Answer(HttpContext http, IRequestExecutorProvider schema)
        {
            if (!http.Request.HasJsonContentType())
            {
                await Refuse(http, StatusCodes.Status415UnsupportedMediaType);
                return;
            }

            var body = await GraphQlRequestBody.ReadAsync(http.Request.Body, http.RequestAborted);
            if (body is not { RefusedWith: null, Query: { } query })
            {
                await Refuse(http, body.RefusedWith ?? StatusCodes.Status400BadRequest);
                return;
            }

            var executor = await schema.GetExecutorAsync(cancellationToken: http.RequestAborted);
            await using var result = await executor.ExecuteAsync(RequestFrom(http, query, body), http.RequestAborted);
            // Whether to compress is settled when the first byte is written, so this has to be known before.
            if (GraphQlAnswerCompression.VouchFor(query, executor.Schema) is { } safe)
            {
                http.Features.Set(safe);
            }

            http.Response.ContentType = "application/json";
            await Formatter.FormatAsync(result, http.Response.BodyWriter, ExecutionResultFormatFlags.None, http.RequestAborted);
        }

        private static IOperationRequest RequestFrom(HttpContext http, string query, GraphQlRequestBody body)
        {
            var request = OperationRequestBuilder.New()
                .SetDocument(query)
                .SetOperationName(body.OperationName)
                .SetUser(http.User)
                .SetServices(http.RequestServices);

            if (body.Variables is JsonElement variables)
            {
                request.SetVariableValues(variables.GetRawText());
            }

            return request.Build();
        }

        private static Task Refuse(HttpContext http, int status)
        {
            var message = status switch
            {
                StatusCodes.Status413PayloadTooLarge => $"The request body is larger than {GraphQlRequestBody.MostKilobytes} KB. Ask for less in one request.",
                StatusCodes.Status415UnsupportedMediaType => "The request body must be JSON. Send it with the content type application/json.",
                _ => "The request body is not a GraphQL request. Send one JSON object with the text \"query\", and optionally the text \"operationName\" and the object \"variables\".",
            };

            http.Response.StatusCode = status;
            return http.Response.WriteAsJsonAsync(new { errors = new[] { new { message } } }, http.RequestAborted);
        }
    }
}
