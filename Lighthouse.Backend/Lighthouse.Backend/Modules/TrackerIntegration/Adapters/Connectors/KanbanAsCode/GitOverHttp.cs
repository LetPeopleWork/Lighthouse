using System.Collections.Concurrent;
using LibGit2Sharp;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Lets the git library talk through the HTTP client of .NET. The library makes this object itself and hands over nothing but
    /// an address, so each read registers its conversation under an address of its own.
    /// </summary>
    internal sealed class GitOverHttp : RpcSmartSubtransport
    {
        private const string Scheme = "lighthouse-cards";

        private static readonly ConcurrentDictionary<string, GitConversation> Conversations = new(StringComparer.Ordinal);

        // The library knows one transport per scheme for the whole process and refuses a second registration.
        private static readonly Lazy<SmartSubtransportRegistration<GitOverHttp>> Registration = new(() => GlobalSettings.RegisterSmartSubtransport<GitOverHttp>(Scheme));

        /// <summary>Makes the conversation reachable for the library until it is disposed.</summary>
        public static Line Open(GitConversation conversation)
        {
            _ = Registration.Value;
            var line = new Line($"{Scheme}://{Guid.NewGuid():N}");
            Conversations[line.Address] = conversation;
            return line;
        }

        protected override SmartSubtransportStream Action(string url, GitSmartSubtransportAction action)
            => new Exchange(this, Conversations[url], action);

        internal sealed class Line(string address) : IDisposable
        {
            public string Address => address;

            public void Dispose() => Conversations.TryRemove(address, out _);
        }

        /// <summary>One question and its answer. The question is sent when the library starts to read.</summary>
        private sealed class Exchange(GitOverHttp transport, GitConversation conversation, GitSmartSubtransportAction action) : SmartSubtransportStream(transport)
        {
            private const int MostBytesAtOnce = 65_536;

            private readonly MemoryStream question = new();

            private HttpResponseMessage? answer;

            public override int Write(Stream dataStream, long length)
            {
                var part = new byte[length];
                dataStream.ReadExactly(part);
                question.Write(part);
                return 0;
            }

            public override int Read(Stream dataStream, long length, out long bytesRead)
            {
                answer ??= action == GitSmartSubtransportAction.UploadPackList ? conversation.AskWhatIsThere() : conversation.AskForThePack(question.ToArray());
                var buffer = new byte[Math.Min(length, MostBytesAtOnce)];
                var read = conversation.Read(answer, buffer);
                dataStream.Write(buffer, 0, read);
                bytesRead = read;
                return 0;
            }

            protected override void Free()
            {
                answer?.Dispose();
                question.Dispose();
                base.Free();
            }
        }
    }
}
