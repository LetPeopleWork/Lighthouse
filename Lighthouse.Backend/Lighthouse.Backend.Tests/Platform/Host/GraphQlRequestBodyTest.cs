using System.Text;
using System.Text.Json;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.Platform.Host
{
    /// <summary>
    /// Which bodies the GraphQL address takes: one JSON object with query text, of at most 100 KB. Every other body is refused
    /// with a status before the schema sees it. And under which name the log speaks of the operation, as that name is the
    /// caller's own text.
    /// </summary>
    [TestFixture]
    public class GraphQlRequestBodyTest
    {
        private const int Limit = 100 * 1024;

        [TestCase("""{"query":"{ __typename }"}""", null, null, TestName = "The query alone is taken")]
        [TestCase("""{"query":"{ __typename }","operationName":"UnitReports","variables":{"level":3}}""", "UnitReports", """{"level":3}""", TestName = "A query with its operation name and variables is taken")]
        [TestCase("""{"query":"{ __typename }","operationName":null,"variables":null}""", null, null, TestName = "An operation name and variables that are null are taken as not given")]
        [TestCase("""{"query":"{ __typename }","extensions":{"persistedQuery":1}}""", null, null, TestName = "A property Lighthouse does not know is ignored")]
        public async Task A_body_with_query_text_is_a_request(string body, string? operationName, string? variables)
        {
            var read = await WhenRead(body);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.RefusedWith, Is.Null, $"WHAT: {body} was refused with {read.RefusedWith}. WHY: GraphQL clients send this form. HOW: take every JSON object with query text.");
                Assert.That(read.Query, Is.EqualTo("{ __typename }"), "WHAT: the query text is not the one sent. WHY: it is what the schema runs. HOW: hand on the text of the property query.");
                Assert.That(read.OperationName, Is.EqualTo(operationName), "WHAT: the operation name is not the one sent. WHY: it says which of several operations runs. HOW: hand on operationName, and nothing when it is null.");
                Assert.That(read.Variables?.GetRawText(), Is.EqualTo(variables), "WHAT: the variables are not the ones sent. WHY: they name the unit that is asked for. HOW: hand on the object as sent, and nothing when it is null.");
            }
        }

        [TestCase("""{"query":"{ __typename }""", TestName = "JSON that breaks off is refused")]
        [TestCase("", TestName = "An empty body is refused")]
        [TestCase("""[{"query":"{ __typename }"}]""", TestName = "Several requests in one array are refused")]
        [TestCase("\"{ __typename }\"", TestName = "A plain text is refused")]
        [TestCase("""{"variables":{}}""", TestName = "A body with no query is refused")]
        [TestCase("""{"query":"  \n "}""", TestName = "A blank query is refused")]
        [TestCase("""{"query":{"kind":"Document"}}""", TestName = "A query that is not text is refused")]
        [TestCase("""{"query":"{ __typename }","operationName":7}""", TestName = "An operation name that is not text is refused")]
        [TestCase("""{"query":"{ __typename }","variables":[1]}""", TestName = "Variables that are not an object are refused")]
        [TestCase("""{"query":"{ __typename } # \ud800"}""", TestName = "A query with half a character is refused")]
        [TestCase("""{"query":"{ __typename }","operationName":"\ud800"}""", TestName = "An operation name with half a character is refused")]
        [TestCase("""{"query":"{ __typename }","\ud800":1}""", TestName = "A property whose name is half a character is refused")]
        public async Task Any_other_body_is_a_bad_request(string body)
        {
            var read = await WhenRead(body);

            Assert.That(read.RefusedWith, Is.EqualTo(400), $"WHAT: the body {body} was answered {read.RefusedWith?.ToString() ?? "as a request"}. WHY: it is no single request with query text, and the caller must learn that rather than get a server error. HOW: refuse it with 400.");
        }

        [TestCase("""{"query":"{ __typename } # café"}""", TestName = "A query that is not sent as UTF-8 is refused")]
        [TestCase("""{"query":"{ __typename }","variables":{"unit":"café"}}""", TestName = "Variables that are not sent as UTF-8 are refused")]
        public async Task A_body_in_another_encoding_than_UTF_8_is_a_bad_request(string body)
        {
            var read = await WhenRead(body, Encoding.Latin1);

            Assert.That(read.RefusedWith, Is.EqualTo(400), $"WHAT: the body {body}, sent as Latin-1, was answered {read.RefusedWith?.ToString() ?? "as a request"}. WHY: JSON is sent as UTF-8, and text in another encoding cannot be read later, so the caller would get a server error. HOW: refuse the whole body with 400 when its bytes are not UTF-8.");
        }

        [Test]
        public async Task A_body_of_exactly_the_limit_is_taken_and_one_byte_more_is_too_large()
        {
            using var full = ABodyOf(Limit);
            using var oneMore = ABodyOf(Limit + 1);

            var taken = await GraphQlRequestBody.ReadAsync(full, CancellationToken.None);
            var refused = await GraphQlRequestBody.ReadAsync(oneMore, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((taken.RefusedWith, taken.Query), Is.EqualTo(((int?)null, "{ __typename }")), "WHAT: a body of exactly 100 KB is not taken. WHY: up to 100 KB is allowed. HOW: refuse only what is above the limit.");
                Assert.That(refused.RefusedWith, Is.EqualTo(413), "WHAT: a body one byte above 100 KB is not refused as too large. WHY: the limit protects the server's memory and holds also when the caller states no length. HOW: count the bytes while reading and answer 413.");
            }
        }

        [Test]
        public async Task Reading_stops_once_the_body_is_above_the_limit()
        {
            using var huge = ABodyOf(Limit * 50);

            await GraphQlRequestBody.ReadAsync(huge, CancellationToken.None);

            Assert.That(huge.HandedOut, Is.InRange(Limit + 1, Limit + ABodyInSmallParts.PartSize), "WHAT: more or less of a too large body was read than it takes to know its size. WHY: a caller who sends without end must not fill the memory. HOW: stop reading at the first byte above the limit.");
        }

        [TestCase("UnitReports")]
        [TestCase("_unitReports2")]
        [TestCase("a234567890b234567890c234567890d234567890e234567890f234567890g234567890h234567890i234567890j234567890", TestName = "A name of exactly 100 characters stands in the log")]
        public async Task An_operation_name_stands_in_the_log_as_sent(string name)
        {
            Assert.That(await NameInTheLogFor(name), Is.EqualTo(name), "WHAT: the log would not name this operation. WHY: an operator finds a slow or failing screen by it. HOW: keep a name of letters, digits and underscores that starts with no digit and has at most 100 characters.");
        }

        [TestCase("a234567890b234567890c234567890d234567890e234567890f234567890g234567890h234567890i234567890j2345678901", TestName = "A name of 101 characters is unnamed")]
        [TestCase("Unit\nReports", TestName = "A name with a line break inside is unnamed")]
        [TestCase("UnitReports\n", TestName = "A name with a line break at its end is unnamed")]
        [TestCase("UnitReports\r\n", TestName = "A name with a Windows line break at its end is unnamed")]
        [TestCase("Unit Reports", TestName = "A name with a space is unnamed")]
        [TestCase("2ndReports", TestName = "A name that starts with a digit is unnamed")]
        [TestCase("UnitR\u00e9ports", TestName = "A name with a letter outside ASCII is unnamed")]
        [TestCase("", TestName = "An empty name is unnamed")]
        [TestCase(null, TestName = "A request without a name is unnamed")]
        public async Task Any_other_operation_name_is_unnamed_in_the_log(string? name)
        {
            Assert.That(await NameInTheLogFor(name), Is.EqualTo("unnamed"), "WHAT: the log would take this text as it was sent. WHY: with a line break or endless text a caller could forge or flood log entries. HOW: write unnamed unless the whole text, to its very end, is a GraphQL name of at most 100 characters.");
        }

        private static async Task<string> NameInTheLogFor(string? operationName)
            => (await WhenRead(JsonSerializer.Serialize(new { query = "{ __typename }", operationName }))).NameForTheLog;

        private static async Task<GraphQlRequestBody> WhenRead(string body, Encoding? sentAs = null)
        {
            using var stream = new ABodyInSmallParts((sentAs ?? Encoding.UTF8).GetBytes(body));
            return await GraphQlRequestBody.ReadAsync(stream, CancellationToken.None);
        }

        private static ABodyInSmallParts ABodyOf(int bytes)
        {
            const string start = """{"query":"{ __typename }","padding":" """;
            const string end = "\"}";
            return new ABodyInSmallParts(Encoding.ASCII.GetBytes(start + new string('x', bytes - start.Length - end.Length) + end));
        }

        /// <summary>A body as the network brings it: in parts, with no length stated, and counted as it is handed out.</summary>
        private sealed class ABodyInSmallParts(byte[] body) : Stream
        {
            public const int PartSize = 1024;

            public int HandedOut { get; private set; }

            public override bool CanRead => true;

            public override bool CanSeek => false;

            public override bool CanWrite => false;

            public override long Length => throw new NotSupportedException();

            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

            public override int Read(Span<byte> buffer)
            {
                var part = body.AsSpan(HandedOut, Math.Min(Math.Min(PartSize, buffer.Length), body.Length - HandedOut));
                part.CopyTo(buffer);
                HandedOut += part.Length;
                return part.Length;
            }

            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
                => Task.FromResult(Read(buffer.AsSpan(offset, count)));

            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
                => ValueTask.FromResult(Read(buffer.Span));

            public override void Flush() => throw new NotSupportedException();

            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

            public override void SetLength(long value) => throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }
}
