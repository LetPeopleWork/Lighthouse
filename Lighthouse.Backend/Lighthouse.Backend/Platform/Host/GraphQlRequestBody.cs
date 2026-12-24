using System.Text.Json;

namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>What a caller sent to the GraphQL address: a request, or the status its body is refused with.</summary>
    public sealed record GraphQlRequestBody(string? Query, string? OperationName, JsonElement? Variables, int? RefusedWith, string NameForTheLog)
    {
        // Nothing is read yet: every body answers neither a request nor a refusal.
        public static Task<GraphQlRequestBody> ReadAsync(Stream body, CancellationToken cancellationToken)
            => Task.FromResult(new GraphQlRequestBody(null, null, null, null, string.Empty));
    }
}
