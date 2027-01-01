using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>A git server that gives the answers a test wrote down, one after the other, and keeps what it was asked. No network is used.</summary>
    internal sealed class ScriptedServer : HttpMessageHandler
    {
        public const string TheAddress = "https://git.example.test/cards";

        private const string Advertisement = "advertisement";

        private const string Result = "result";

        private readonly Queue<HttpResponseMessage> answers = new();

        /// <summary>The body of each question, or the address when it has none.</summary>
        public List<string> Questions { get; } = [];

        public static string Line(string text) => $"{(Encoding.UTF8.GetByteCount(text) + 5).ToString("x4", CultureInfo.InvariantCulture)}{text}\n";

        /// <summary>The newest commit as a server names it, which is the only way to get one.</summary>
        public static async Task<NewestCommit> Names(string id, string offers, string address = TheAddress, string? token = null)
        {
            using var server = new ScriptedServer().ThenNames(offers, $"{id} HEAD");
            return await NewestCommit.AskAsync(server.Talk(address: address, token: token), branch: string.Empty, CancellationToken.None);
        }

        public GitConversation Talk(ReadAllowance? allowance = null, string address = TheAddress, string? token = null)
            => new(new HttpClient(this), CardRepositoryAddress.From(address, token), allowance ?? new ReadAllowance(10_000_000));

        public ScriptedServer ThenNames(string offers, params string[] branches)
            => ThenSays(Advertisement, [Line("# service=git-upload-pack"), "0000", .. branches.Select((branch, number) => Line(number == 0 ? $"{branch}\0{offers}" : branch)), "0000"]);

        public ScriptedServer ThenSaysWhatIsThere(string text) => ThenSays(Advertisement, text);

        public ScriptedServer ThenSaysAsTheResult(params string[] lines) => ThenSays(Result, lines);

        public ScriptedServer ThenSends(byte[] pack, string before = "0008NAK\n")
        {
            const int MostInOneLine = 60_000;
            List<byte> body = [.. Encoding.ASCII.GetBytes(before)];
            foreach (var part in pack.Chunk(MostInOneLine))
            {
                body.AddRange([.. Encoding.ASCII.GetBytes((part.Length + 5).ToString("x4", CultureInfo.InvariantCulture)), 1, .. part]);
            }

            return Then(200, Result, new ByteArrayContent([.. body, .. "0000"u8]));
        }

        public ScriptedServer ThenStreams(Stream body) => Then(200, Result, new StreamContent(body));

        public ScriptedServer ThenAnswersWith(int status, Uri? location = null)
        {
            var answer = new HttpResponseMessage((HttpStatusCode)status);
            answer.Headers.Location = location;
            answers.Enqueue(answer);
            return this;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Questions.Add(request.Content is null ? request.RequestUri!.ToString() : await request.Content.ReadAsStringAsync(cancellationToken));
            return answers.Dequeue();
        }

        private ScriptedServer ThenSays(string kind, params string[] lines) => Then(200, kind, new ByteArrayContent(Encoding.UTF8.GetBytes(string.Concat(lines))));

        private ScriptedServer Then(int status, string kind, HttpContent content)
        {
            content.Headers.ContentType = new MediaTypeHeaderValue($"application/x-git-upload-pack-{kind}");
            answers.Enqueue(new HttpResponseMessage((HttpStatusCode)status) { Content = content });
            return this;
        }
    }
}
