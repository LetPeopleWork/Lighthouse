using System.Net;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>Where the limits of one conversation lie exactly. No server is asked: the answers are made here.</summary>
    [TestFixture]
    public class GitConversationTest
    {
        private const string NotFoundOrNoAccess = "The repository was not found, or the token has no access to it.";

        [TestCase(300, "The repository has another address now. Enter https://git.example.test/moved instead.")]
        [TestCase(400, NotFoundOrNoAccess)]
        [TestCase(500, "The server git.example.test answered with the error 500. Try again later.")]
        public void EachStatus_IsRefusedAsWhatItMeans(int status, string message)
        {
            using var answer = new HttpResponseMessage((HttpStatusCode)status);
            answer.Headers.Location = new Uri("https://git.example.test/moved/info/refs");
            using var http = ClientThatGets(() => answer);

            Assert.That(() => ConversationOver(http).AskWhatIsThere(), Throws.TypeOf<KanbanAsCodeReadException>().With.Message.EqualTo(message));
        }

        [Test]
        public void AnAnswerOfExactlyTheLimit_IsReadAndOneByteMoreIsNot()
        {
            using var http = new HttpClient();
            using var answer = new HttpResponseMessage { Content = new ByteArrayContent(new byte[11]) };
            var conversation = ConversationOver(http, mostBytes: 10);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(conversation.Read(answer, new byte[10]), Is.EqualTo(10));
            Assert.That(() => conversation.Read(answer, new byte[10]), Throws.TypeOf<KanbanAsCodeReadException>().With.Message.StartsWith("The repository is larger than "));
        }

        private static readonly Exception[] BrokenConnections = [new HttpRequestException("reset"), new IOException("reset")];

        [TestCaseSource(nameof(BrokenConnections))]
        public void AConnectionThatBreaks_EndsTheConversationAndTheReasonIsKept(Exception failure)
        {
            using var http = ClientThatGets(() => throw failure);
            var conversation = ConversationOver(http);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(conversation.AskWhatIsThere, Throws.Exception.SameAs(failure));
            Assert.That(conversation.EndedBecause?.Message, Does.StartWith("The server git.example.test could not be reached"));
        }

        private static GitConversation ConversationOver(HttpClient http, long mostBytes = 1_000)
            => new(http, CardRepositoryAddress.From("https://git.example.test/cards", token: null), mostBytes, CancellationToken.None);

        private static HttpClient ClientThatGets(Func<HttpResponseMessage> answer) => new(new Answering(answer));

        private sealed class Answering(Func<HttpResponseMessage> answer) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(answer());
        }
    }
}
