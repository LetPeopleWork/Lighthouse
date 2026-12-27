using System.IO.Compression;
using System.Text;
using System.Text.Json;
using HotChocolate.Types;
using Lighthouse.Backend.Configuration;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Platform.Host;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl
{
    /// <summary>
    /// An answer to a question that asks only fields known to hold no secret travels compressed; one field nobody vouched
    /// for keeps the whole answer as it is. The question goes through the real address and the real compression step, with
    /// no web host.
    /// </summary>
    public class OnlyMarkedAnswersAreCompressedTest : FlowMetricsAtThePortTest
    {
        private const string FromTo = "from: \"2026-09-21\", to: \"2026-09-30\"";

        private const string AllMarked =
            $"query Marked {{ unit(level: 1, number: 7) {{ level number __typename flowMetrics({FromTo}) {{ throughput {{ ...rows }} arrivals {{ total }} throughputComparison {{ total comparison {{ direction }} }} arrivalsComparison {{ dailyAverage }} }} }} }} fragment rows on ItemsPerDay {{ total days {{ itemIds }} items {{ name tags estimate {{ value }} }} }}";

        private const string UnmarkedOnQuery =
            $"{{ unmarkedOnQuery unit(level: 1, number: 7) {{ flowMetrics({FromTo}) {{ throughput {{ total }} }} }} }}";

        private const string UnmarkedOnUnit =
            $"{{ unit(level: 1, number: 7) {{ unmarkedOnUnit flowMetrics({FromTo}) {{ throughput {{ total }} }} }} }}";

        private const string UnmarkedOnItem =
            $"{{ unit(level: 1, number: 7) {{ flowMetrics({FromTo}) {{ throughput {{ total items {{ name ... on FlowItem {{ unmarkedOnItem }} }} }} }} }} }}";

        private const string MarkedTotals =
            $"query Totals {{ unit(level: 1, number: 7) {{ flowMetrics({FromTo}) {{ arrivals {{ total }} }} }} }}";

        private const string UnmarkedInNestedFragment =
            $"{MarkedTotals} query Rows {{ unit(level: 1, number: 7) {{ flowMetrics({FromTo}) {{ throughput {{ ...rows }} }} }} }} fragment rows on ItemsPerDay {{ total items {{ ...names }} }} fragment names on FlowItem {{ name unmarkedOnItem }}";

        private const string TwoMarkedQuestions = $"{MarkedTotals} {AllMarked}";

        private const string UnmarkedBetweenMarked =
            $"{MarkedTotals} query Unmarked {{ unit(level: 1, number: 7) {{ flowMetrics({FromTo}) {{ throughput {{ total }} }} }} unmarkedOnQuery }} {AllMarked}";

        private IServiceCollection registrations = new ServiceCollection();

        [TestCase(AllMarked, null)]
        [TestCase(TwoMarkedQuestions, "Marked")]
        public async Task An_answer_of_marked_fields_only_is_sent_compressed(string question, string? operationName)
        {
            await GivenTheAddressWithCompression(switchedOn: true);

            var answer = await WhenPosted(question, accepts: "br", operationName);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Encoding, Is.EqualTo("br"), $"WHAT: the answer to a question of marked fields only came with the encoding '{answer.Encoding}'. WHY: these answers list every item and are slow on a poor connection; REST sends the same content compressed. HOW: let the address say, before the first byte, that every asked field is marked.");
                Assert.That(answer.Text, Does.Contain("Pay by card").And.Not.Contain("errors"), $"WHAT: the unpacked answer is not the metrics: {answer.Text}. WHY: a client must read what it asked for. HOW: compress the whole answer and nothing else.");
            }
        }

        [TestCase(UnmarkedOnQuery)]
        [TestCase(UnmarkedOnUnit)]
        [TestCase(UnmarkedOnItem)]
        [TestCase(UnmarkedInNestedFragment, "Rows")]
        [TestCase(UnmarkedBetweenMarked, "Unmarked")]
        public async Task One_field_without_the_mark_keeps_the_whole_answer_uncompressed(string question, string? operationName = null)
        {
            await GivenTheAddressWithCompression(switchedOn: true);

            var answer = await WhenPosted(question, accepts: "br", operationName);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Encoding, Is.Empty, "WHAT: an answer with a field nobody vouched for was compressed. WHY: next to text an attacker can place, the size of a compressed answer gives a secret away. HOW: compress only when every asked field, in fragments too, carries the mark or follows a marked parent.");
                Assert.That(answer.Text, Does.Contain("nobody vouched for this").And.Contain("\"total\":").And.Not.Contain("errors"), $"WHAT: the question was not answered, so it shows nothing about compression: {answer.Text}. WHY: the marked and the unmarked field have to travel together. HOW: answer the metrics of the unit next to the field.");
            }
        }

        [TestCase("mutation Change { __typename }")]
        [TestCase("{ unit(level: 1, number: 7 { level }")]
        public async Task A_change_or_a_question_that_cannot_be_read_is_answered_uncompressed(string question)
        {
            await GivenTheAddressWithCompression(switchedOn: true);

            var answer = await WhenPosted(question, accepts: "br");

            Assert.That((answer.Encoding, answer.Text.Length > 0), Is.EqualTo((string.Empty, true)), $"WHAT: '{question}' was answered compressed or not at all. WHY: the answer to a change can hold something new and secret, and nothing is known about a question that cannot be read. HOW: answer no for everything but a readable query.");
        }

        [TestCase(false, "br")]
        [TestCase(true, null)]
        public async Task Marked_fields_are_sent_as_they_are_when_compression_is_off_or_not_accepted(bool switchedOn, string? accepts)
        {
            await GivenTheAddressWithCompression(switchedOn);

            var answer = await WhenPosted(AllMarked, accepts);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Encoding, Is.Empty, $"WHAT: with the switch {switchedOn} and Accept-Encoding '{accepts}' the answer came compressed. WHY: the operator's switch and what the client can read count for every address. HOW: let the mark add a yes, never overrule a no.");
                Assert.That(answer.Text, Does.Contain("Pay by card"), $"WHAT: the metrics were not answered: {answer.Text}. WHY: only the encoding may change. HOW: answer the same content uncompressed.");
            }
        }

        private async Task GivenTheAddressWithCompression(bool switchedOn)
        {
            await GivenAccessRulesAreOnAndMetricsCanBeAsked(
                services =>
                {
                    services.AddRouting();
                    services.AddResponseCompression(options =>
                    {
                        options.EnableForHttps = true;
                        options.Providers.Add<BrotliCompressionProvider>();
                    });
                    services.AddSingleton(new ResponseCompressionConfiguration { Enabled = switchedOn });
                    services.AddSingleton<IResponseCompressionProvider, BreachSafeResponseCompressionProvider>();
                    registrations = services;
                },
                schema => schema.AddTypeExtension<UnmarkedQueryField>().AddTypeExtension<UnmarkedUnitField>().AddTypeExtension<UnmarkedItemField>());
            await GivenALeafUnitWithItems(7);
        }

        private async Task<(string Encoding, string Text)> WhenPosted(string question, string? accepts, string? operationName = null)
        {
            await using var provider = registrations.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            var routes = new Routes(provider);
            routes.MapGraphQlApi();
            var address = routes.DataSources.SelectMany(source => source.Endpoints).Single();
            var app = new ApplicationBuilder(provider);
            app.UseResponseCompression();
            app.Run(address.RequestDelegate!);

            using var sent = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new { query = question, operationName }));
            using var received = new MemoryStream();
            var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider, User = Alex };
            http.SetEndpoint(address);
            http.Request.Method = HttpMethods.Post;
            http.Request.Scheme = "https";
            http.Request.ContentType = "application/json";
            http.Request.Body = sent;
            http.Response.Body = received;
            if (accepts is not null)
            {
                http.Request.Headers.AcceptEncoding = accepts;
            }

            await app.Build()(http);

            var encoding = http.Response.Headers.ContentEncoding.ToString();
            received.Position = 0;
            await using Stream plain = encoding == "br" ? new BrotliStream(received, CompressionMode.Decompress) : received;
            using var reader = new StreamReader(plain, Encoding.UTF8);
            return (encoding, await reader.ReadToEndAsync());
        }

        private sealed class Routes(IServiceProvider services) : IEndpointRouteBuilder
        {
            public IServiceProvider ServiceProvider { get; } = services;

            public ICollection<EndpointDataSource> DataSources { get; } = [];

            public IApplicationBuilder CreateApplicationBuilder() => new ApplicationBuilder(ServiceProvider);
        }

        [ExtendObjectType("Query")]
        private sealed class UnmarkedQueryField
        {
            [ChecksAccessItself("Says the same to everybody.")]
            public string UnmarkedOnQuery() => "nobody vouched for this";
        }

        [ExtendObjectType("Unit")]
        private sealed class UnmarkedUnitField
        {
            [ChecksAccessItself("Says the same to everybody.")]
            public string UnmarkedOnUnit() => "nobody vouched for this";
        }

        [ExtendObjectType("FlowItem")]
        private sealed class UnmarkedItemField
        {
            public string UnmarkedOnItem() => "nobody vouched for this";
        }
    }
}
