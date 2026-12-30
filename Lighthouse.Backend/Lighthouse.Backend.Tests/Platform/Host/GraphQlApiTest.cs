using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Execution;
using HotChocolate.Types;
using Lighthouse.Backend.Platform.Host;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Platform.Host
{
    /// <summary>What the GraphQL server does whatever its schema holds, asked of a schema that is not Lighthouse's own.</summary>
    [TestFixture]
    public class GraphQlApiTest
    {
        [Test]
        public async Task A_request_is_answered_without_a_clock_being_set_up_for_it()
        {
            Assert.That(await ErrorsOf("{ name }"), Is.Empty);
        }

        [Test]
        public async Task A_request_that_costs_too_much_is_refused()
        {
            var errors = await ErrorsOf("{ costly }");

            Assert.That(errors.Select(error => error.Code), Has.One.EqualTo("HC0047"));
        }

        private static async Task<IReadOnlyList<IError>> ErrorsOf(string request)
        {
            var services = new ServiceCollection().AddLogging();
            services.AddGraphQlApi()
                .AddTypeExtension<Reads>()
                .AddTypeExtension<Changes>();
            await using var provider = services.BuildServiceProvider();

            var result = (OperationResult)await provider.ExecuteRequestAsync(request);
            return [.. result.Errors];
        }

        [ExtendObjectType("Query")]
        internal sealed class Reads
        {
            public string Name() => "Payments";

            [Cost(1_000_000)]
            public string Costly() => "Payments";
        }

        [ExtendObjectType("Mutation")]
        internal sealed class Changes
        {
            public string Rename() => "Payments";
        }
    }
}
