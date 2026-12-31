using System.Reflection;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.Swagger;
using Microsoft.AspNetCore.Mvc.Routing;

namespace Lighthouse.Backend.Tests.API.Swagger
{
    /// <summary>
    /// What a client learns about the addresses of the tracker connections: each one the GraphQL schema replaces is deprecated.
    /// The address the provider sends the browser back to stays. It builds the description from the code and starts no host.
    /// </summary>
    [TestFixture]
    public class ConnectionRoutesAreDeprecatedTest
    {
        private const string Connections = "/api/v1/worktrackingsystemconnections";
        private const string OneConnection = $"{Connections}/{{workTrackingSystemConnectionId}}";
        private const string Boards = "/api/v1/wizards/{workTrackingSystemConnectionId}/boards";
        private const string Callback = "GET /api/oauth/callback";

        private static readonly string[] Replaced =
        [
            $"GET {Connections}",
            $"POST {Connections}",
            $"GET {Connections}/summary",
            $"GET {Connections}/supported",
            $"POST {Connections}/validate",
            $"GET {OneConnection}",
            $"PUT {OneConnection}",
            $"DELETE {OneConnection}",
            $"GET {OneConnection}/additional-fields",
            $"PUT {OneConnection}/additional-fields",
            $"GET {OneConnection}/write-back-mappings",
            $"PUT {OneConnection}/write-back-mappings/{{appliesTo}}",
            $"GET {Boards}",
            $"GET {Boards}/{{boardId}}",
            "POST /api/oauth/{providerKey}/connect",
            "POST /api/oauth/{providerKey}/disconnect",
        ];

        [Test]
        public void Every_replaced_address_is_marked_deprecated_and_the_callback_is_not()
        {
            var paths = JsonNode.Parse(OpenApiDocumentWriter.BuildDocumentText())!["paths"]!.AsObject();
            var operations = paths
                .SelectMany(path => path.Value!.AsObject().Select(operation => (
                    Name: $"{operation.Key.ToUpperInvariant()} {path.Key}",
                    IsDeprecated: operation.Value?["deprecated"]?.GetValue<bool>() == true)))
                .ToDictionary(operation => operation.Name, operation => operation.IsDeprecated, StringComparer.OrdinalIgnoreCase);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Replaced.Append(Callback).Where(name => !operations.ContainsKey(name)), Is.Empty,
                    "WHAT: these addresses are gone from the description. WHY: they stay until REST goes. HOW: keep them.");
                Assert.That(Replaced.Where(name => operations.TryGetValue(name, out var deprecated) && !deprecated), Is.Empty,
                    "WHAT: these addresses are not marked deprecated. WHY: a client learns from the description to move to GraphQL. HOW: mark each of these actions as replaced by GraphQL.");
                Assert.That(operations.GetValueOrDefault(Callback), Is.False,
                    "WHAT: the callback is marked deprecated. WHY: the providers send the browser there and nothing replaces it. HOW: leave it unmarked.");
            }
        }

        // The health addresses have no v1 route and so are not in the description; only the mark in the code can say it.
        [Test]
        public void Both_health_addresses_carry_the_mark()
        {
            var marked = typeof(ConnectionHealthController)
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(action => action.IsDefined(typeof(HttpMethodAttribute), inherit: false))
                .Where(action => action.IsDefined(typeof(ReplacedByGraphQlAttribute), inherit: false)
                    || typeof(ConnectionHealthController).IsDefined(typeof(ReplacedByGraphQlAttribute), inherit: false))
                .Select(action => action.Name);

            Assert.That(marked, Is.EquivalentTo(new[] { nameof(ConnectionHealthController.GetHealth), nameof(ConnectionHealthController.TestConnection) }),
                "WHAT: not both health actions carry the mark. WHY: GraphQL replaces them. HOW: mark both as replaced by GraphQL.");
        }
    }
}
