using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Types;
using Lighthouse.Backend.Platform.Host;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Platform.Host
{
    /// <summary>
    /// The question is answered before anything has checked the request, so a request that the library will refuse must get
    /// an answer too: no, it asks no tracker.
    /// </summary>
    [TestFixture]
    public class TrackerQuestionsTest
    {
        private ISchemaDefinition schema = null!;

        [OneTimeSetUp]
        public async Task GivenASchemaWithFieldsThatAskATracker()
        {
            schema = await new ServiceCollection()
                .AddGraphQL()
                .AddQueryType<Reads>()
                .AddMutationType<Changes>()
                .BuildSchemaAsync();
        }

        [TestCase("{ boards }", null, TestName = "A read that asks a tracker")]
        [TestCase("mutation { check }", null, TestName = "A change that asks a tracker")]
        [TestCase("{ connection { boards } }", null, TestName = "A field further down asks a tracker")]
        [TestCase("{ boards }", "", TestName = "An empty operation name stands for the only operation")]
        [TestCase("query A { name } query B { boards }", "B", TestName = "The operation asked for is the one that asks a tracker")]
        [TestCase("{ ... { boards } }", null, TestName = "An inline fragment without a type")]
        [TestCase("{ name ...A } fragment A on Query { ...B } fragment B on Query { boards }", null, TestName = "A fragment inside a fragment")]
        public void A_request_with_a_field_that_asks_a_tracker_is_found(string request, string? operation)
        {
            Assert.That(AsksATracker(request, operation), Is.True);
        }

        [TestCase("{ name }", null, TestName = "A read that asks no tracker")]
        [TestCase("mutation { rename }", null, TestName = "A change that asks no tracker")]
        [TestCase("query A { name } query B { boards }", "A", TestName = "Only another operation asks a tracker")]
        [TestCase("{ boards", null, TestName = "A request that cannot be read")]
        [TestCase("query A { boards }", "C", TestName = "An operation that is not in the request")]
        [TestCase("fragment A on Query { boards }", null, TestName = "A request without an operation")]
        [TestCase("{ ...Missing }", null, TestName = "A fragment that is not in the request")]
        [TestCase("{ ...A } fragment A on Missing { boards }", null, TestName = "A fragment on a type that does not exist")]
        [TestCase("{ name { boards } }", null, TestName = "Fields asked of a text")]
        [TestCase("{ missing { boards } }", null, TestName = "Fields asked of a field that does not exist")]
        [TestCase("{ ...A } fragment A on Query { ...B } fragment B on Query { ...A }", null, TestName = "Fragments that lead back into each other")]
        public void A_request_without_one_is_not_even_when_the_library_will_refuse_it(string request, string? operation)
        {
            Assert.That(AsksATracker(request, operation), Is.False);
        }

        private bool AsksATracker(string request, string? operation)
            => TrackerQuestions.AreAskedBy(OperationRequestBuilder.New().SetDocument(request).SetOperationName(operation).Build(), schema);

        [ObjectType("Query")]
        internal sealed class Reads
        {
            public string Name() => "Payments";

            [AsksTheTracker]
            public string Boards() => "Board";

            public Connection Connection() => new();
        }

        [ObjectType]
        internal sealed class Connection
        {
            [AsksTheTracker]
            public string Boards() => "Board";
        }

        [ObjectType("Mutation")]
        internal sealed class Changes
        {
            [AsksTheTracker]
            public string Check() => "valid";

            public string Rename() => "Payments";
        }
    }
}
