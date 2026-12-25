using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.Unicode;

namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>What a caller sent to the GraphQL address: a request, or the status its body is refused with.</summary>
    public sealed partial record GraphQlRequestBody(string? Query, string? OperationName, JsonElement? Variables, int? RefusedWith, string NameForTheLog)
    {
        internal const int MostKilobytes = 100;

        private const int MostBytes = MostKilobytes * 1024;

        private const string Unnamed = "unnamed";

        /// <summary>Stops reading at the limit, whatever length the caller states or sends.</summary>
        public static async Task<GraphQlRequestBody> ReadAsync(Stream body, CancellationToken cancellationToken)
        {
            using var read = new MemoryStream();
            var part = new byte[4096];
            int count;
            while ((count = await body.ReadAsync(part, cancellationToken)) > 0)
            {
                await read.WriteAsync(part.AsMemory(0, count), cancellationToken);
                if (read.Length > MostBytes)
                {
                    return Refused(StatusCodes.Status413PayloadTooLarge);
                }
            }

            return Parse(read.GetBuffer().AsMemory(0, (int)read.Length)) ?? Refused(StatusCodes.Status400BadRequest);
        }

        private static GraphQlRequestBody? Parse(ReadOnlyMemory<byte> json)
        {
            // The parser takes text it cannot decode, and only a later read of that text fails.
            if (!Utf8.IsValid(json.Span))
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(json);
                return document.RootElement.ValueKind == JsonValueKind.Object ? From(document.RootElement) : null;
            }
            catch (Exception unreadable) when (unreadable is JsonException or InvalidOperationException)
            {
                // Half of a character, written as an escape, is valid JSON but no text: reading it is an invalid operation.
                return null;
            }
        }

        private static GraphQlRequestBody? From(JsonElement request)
        {
            var query = Given(request, "query");
            var operationName = Given(request, "operationName");
            var variables = Given(request, "variables");

            if (query is not { ValueKind: JsonValueKind.String }
                || operationName is not (null or { ValueKind: JsonValueKind.String })
                || variables is not (null or { ValueKind: JsonValueKind.Object }))
            {
                return null;
            }

            var text = query.Value.GetString();
            var name = operationName?.GetString();
            return string.IsNullOrWhiteSpace(text) ? null : new GraphQlRequestBody(text, name, variables?.Clone(), null, SafeToLog(name));
        }

        // A caller could forge log entries with a line break in the name, so only a real GraphQL name is kept.
        private static string SafeToLog(string? name) => name is not null && AName().IsMatch(name) ? name : Unnamed;

        private static JsonElement? Given(JsonElement request, string property)
            => request.TryGetProperty(property, out var value) && value.ValueKind != JsonValueKind.Null ? value : null;

        private static GraphQlRequestBody Refused(int status) => new(null, null, null, status, Unnamed);

        [GeneratedRegex(@"\A[_A-Za-z][_0-9A-Za-z]{0,99}\z")]
        private static partial Regex AName();
    }
}
