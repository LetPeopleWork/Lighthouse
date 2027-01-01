using System.Net.Http.Headers;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// The requests of one read and what the answers mean. A token goes to the address of the connection and to no other,
    /// because a redirect is never followed. Whatever arrives is counted, also what nobody needs.
    /// </summary>
    internal sealed class GitConversation(HttpClient http, CardRepositoryAddress address, ReadAllowance allowance)
    {
        private const string WhatIsThere = "/info/refs";

        private const string TheService = "git-upload-pack";

        public CardRepositoryAddress Address => address;

        public async Task<T> AskWhatIsThereAsync<T>(Func<PacketLines, Task<T>> read, CancellationToken stop)
            where T : class
            => await AskAsync<T>(address.RequestTo($"{WhatIsThere}?service={TheService}", content: null), "advertisement", async answer => await read(answer), stop)
                ?? throw KanbanAsCodeReadException.NotFoundOrNoAccess();

        /// <summary>What the server sent, or nothing when it refuses this question but perhaps not another one.</summary>
        public Task<T?> AskForObjectsAsync<T>(byte[] question, Func<PacketLines, Task<T?>> read, CancellationToken stop)
            where T : class
        {
            var content = new ByteArrayContent(question);
            content.Headers.ContentType = new MediaTypeHeaderValue($"application/x-{TheService}-request");
            return AskAsync(address.RequestTo($"/{TheService}", content), "result", read, stop);
        }

        private async Task<T?> AskAsync<T>(HttpRequestMessage request, string expected, Func<PacketLines, Task<T?>> read, CancellationToken stop)
            where T : class
        {
            try
            {
                using (request)
                {
                    using var answer = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stop);
                    if (IsAboutTheQuestion((int)answer.StatusCode))
                    {
                        return null;
                    }

                    if (WhatIsWrongWith(answer, request.RequestUri!, $"application/x-{TheService}-{expected}") is { } refusal)
                    {
                        throw refusal;
                    }

                    await using var body = new CountedStream(await answer.Content.ReadAsStreamAsync(stop), allowance);
                    return await read(new PacketLines(body));
                }
            }
            catch (Exception failure) when (failure is HttpRequestException or IOException)
            {
                stop.ThrowIfCancellationRequested();
                throw failure is HttpRequestException { HttpRequestError: HttpRequestError.SecureConnectionError }
                    ? KanbanAsCodeReadException.NotTrusted(address.Host)
                    : KanbanAsCodeReadException.NotReached(address.Host);
            }
        }

        // These four are about the one who asks, and then another question would not help.
        private static bool IsAboutTheQuestion(int status) => status is >= 400 and < 500 and not (401 or 403 or 404 or 429);

        private KanbanAsCodeReadException? WhatIsWrongWith(HttpResponseMessage answer, Uri asked, string expectedContent) => (int)answer.StatusCode switch
        {
            200 when answer.Content.Headers.ContentType?.MediaType == expectedContent => null,
            200 => KanbanAsCodeReadException.NotARepository(),
            >= 300 and < 400 => NewAddressIn(answer, asked) is { } newAddress ? KanbanAsCodeReadException.Moved(newAddress) : KanbanAsCodeReadException.NotFoundOrNoAccess(),
            429 or >= 500 => KanbanAsCodeReadException.ServerError(address.Host, (int)answer.StatusCode),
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

        /// <summary>Passes on what arrives and counts it on the way.</summary>
        private sealed class CountedStream(Stream arriving, ReadAllowance allowance) : Stream
        {
            public override bool CanRead => true;

            public override bool CanSeek => false;

            public override bool CanWrite => false;

            public override long Length => throw new NotSupportedException();

            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                var read = await arriving.ReadAsync(buffer, cancellationToken);
                allowance.Take(read);
                return read;
            }

            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
                => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

            public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            public override void Flush() => throw new NotSupportedException();

            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

            public override void SetLength(long value) => throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    arriving.Dispose();
                }

                base.Dispose(disposing);
            }
        }
    }
}
