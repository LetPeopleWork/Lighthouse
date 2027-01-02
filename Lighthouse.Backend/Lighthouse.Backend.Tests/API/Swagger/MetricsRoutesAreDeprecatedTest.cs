using System.Text.Json.Nodes;

namespace Lighthouse.Backend.Tests.API.Swagger
{
    /// <summary>
    /// What the API description tells a client about the metrics of a unit on any level: every REST operation below a
    /// metrics address is deprecated, because the GraphQL schema answers the same questions. It builds the description
    /// from the code and starts no host; that the committed openapi/v1.json equals this build is checked beside it.
    /// </summary>
    [TestFixture]
    public class MetricsRoutesAreDeprecatedTest
    {
        private const int MetricsOperations = 79;

        private const int OtherDeprecatedOperations = 107;

        [Test]
        public void Every_metrics_operation_is_marked_deprecated_and_no_other_operation_gains_the_mark()
        {
            var operations = OperationsOf(JsonNode.Parse(OpenApiDocumentWriter.BuildDocumentText())!);
            var metrics = operations.Where(operation => operation.IsMetrics).ToList();
            var unmarked = metrics.Where(operation => !operation.IsDeprecated).Select(operation => operation.Name).ToList();
            var otherMarked = operations.Where(operation => !operation.IsMetrics && operation.IsDeprecated).Select(operation => operation.Name).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics, Has.Count.EqualTo(MetricsOperations),
                    "WHAT: the description lists another number of operations below a metrics address. WHY: the REST addresses stay as they were, and a lost or missed one would go unchecked here. HOW: keep every metrics route; a new metric is offered over GraphQL only.");
                Assert.That(unmarked, Is.Empty,
                    $"WHAT: {unmarked.Count} of {metrics.Count} metrics operations are not marked deprecated. WHY: a client learns from the description to move to GraphQL. HOW: mark each of these actions as replaced by GraphQL.");
                Assert.That(otherMarked, Has.Count.EqualTo(OtherDeprecatedOperations),
                    $"WHAT: the number of deprecated operations outside the metrics changed; they are now {string.Join(", ", otherMarked)}. WHY: only the metrics are replaced here. HOW: mark the metrics actions one by one and nothing else; a change that replaces another route raises this number on purpose.");
            }
        }

        private static List<(string Name, bool IsMetrics, bool IsDeprecated)> OperationsOf(JsonNode document)
        {
            return document["paths"]!.AsObject()
                .SelectMany(path => path.Value!.AsObject().Select(operation => (
                    Name: $"{operation.Key.ToUpperInvariant()} {path.Key}",
                    IsMetrics: path.Key.Split('/').Contains("metrics", StringComparer.OrdinalIgnoreCase),
                    IsDeprecated: operation.Value?["deprecated"]?.GetValue<bool>() == true)))
                .ToList();
        }
    }
}
