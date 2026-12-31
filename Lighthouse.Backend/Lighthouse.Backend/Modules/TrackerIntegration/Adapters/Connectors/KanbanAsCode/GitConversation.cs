using System.Net.Http.Headers;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// The requests of one read and what the answers mean. The git library asks through it and never opens a connection itself, so
    /// the limits hold while a server is silent, and a token goes to no other address.
    /// </summary>
    internal sealed class GitConversation(HttpClient http, CardRepositoryAddress address, long mostBytes, CancellationToken stop)
    {
        private const string WhatIsThere = "/info/refs";

        private const string TheService = "git-upload-pack";

        private long received;

        /// <summary>Why the conversation ended early. The git library passes on only a text, so the reason is kept here.</summary>
        public Exception? EndedBecause { get; private set; }

        public HttpResponseMessage AskWhatIsThere()
            => Ask(address.RequestTo($"{WhatIsThere}?service={TheService}", content: null), $"application/x-{TheService}-advertisement");

        public HttpResponseMessage AskForThePack(byte[] question)
        {
            var content = new ByteArrayContent(question);
            content.Headers.ContentType = new MediaTypeHeaderValue($"application/x-{TheService}-request");
            return Ask(address.RequestTo($"/{TheService}", content), $"application/x-{TheService}-result");
        }

        public int Read(HttpResponseMessage answer, byte[] buffer) => Remembering(() =>
        {
            // The git library calls from a thread of its own read and can only wait.
            var body = answer.Content.ReadAsStreamAsync(stop).GetAwaiter().GetResult();
            var read = body.ReadAsync(buffer, stop).AsTask().GetAwaiter().GetResult();
            received += read;
            return received <= mostBytes ? read : throw KanbanAsCodeReadException.TooLarge(mostBytes);
        });

        private HttpResponseMessage Ask(HttpRequestMessage request, string expectedContent) => Remembering(() =>
        {
            using (request)
            {
                var answer = http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stop).GetAwaiter().GetResult();
                if (WhatIsWrongWith(answer, request.RequestUri!, expectedContent) is not { } refusal)
                {
                    return answer;
                }

                answer.Dispose();
                throw refusal;
            }
        });

        private T Remembering<T>(Func<T> step)
        {
            try
            {
                return step();
            }
            catch (HttpRequestException failure)
            {
                EndedBecause = failure.HttpRequestError == HttpRequestError.SecureConnectionError
                    ? KanbanAsCodeReadException.NotTrusted(address.Host)
                    : KanbanAsCodeReadException.NotReached(address.Host);
                throw;
            }
            catch (IOException)
            {
                EndedBecause = KanbanAsCodeReadException.NotReached(address.Host);
                throw;
            }
            catch (Exception reason) when (reason is KanbanAsCodeReadException or OperationCanceledException)
            {
                EndedBecause = reason;
                throw;
            }
        }

        private KanbanAsCodeReadException? WhatIsWrongWith(HttpResponseMessage answer, Uri asked, string expectedContent) => (int)answer.StatusCode switch
        {
            200 when answer.Content.Headers.ContentType?.MediaType == expectedContent => null,
            200 => KanbanAsCodeReadException.NotARepository(),
            >= 300 and < 400 => NewAddressIn(answer, asked) is { } newAddress ? KanbanAsCodeReadException.Moved(newAddress) : KanbanAsCodeReadException.NotFoundOrNoAccess(),
            >= 500 and var status => KanbanAsCodeReadException.ServerError(address.Host, status),
            _ => KanbanAsCodeReadException.NotFoundOrNoAccess(),
        };

        // The server chose this text, so only the parts that make up an address are taken from it. A redirect to anything else is
        // most often a sign-in page.
        private string? NewAddressIn(HttpResponseMessage answer, Uri asked)
        {
            if (answer.Headers.Location is not { } location
                || !Uri.TryCreate(asked, location, out var target)
                || target.Scheme != Uri.UriSchemeHttps
                || !target.AbsolutePath.EndsWith(WhatIsThere, StringComparison.Ordinal))
            {
                return null;
            }

            var newAddress = $"{target.Scheme}://{target.Authority}{target.AbsolutePath[..^WhatIsThere.Length]}";
            return newAddress == address.ToString() ? null : newAddress;
        }
    }
}
