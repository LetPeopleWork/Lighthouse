using System.Text.Json.Nodes;

namespace Lighthouse.Backend.Tests.API.Swagger
{
    [TestFixture]
    public class OpenApiCommittedDocumentTest
    {
        private string builtText = string.Empty;

        [OneTimeSetUp]
        public void BuildTheDocumentOnce()
        {
            builtText = OpenApiDocumentWriter.BuildDocumentText();
        }

        [Test]
        public void Document_built_twice_gives_identical_text_in_the_committed_form()
        {
            var builtAgain = OpenApiDocumentWriter.BuildDocumentText();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(builtAgain, Is.EqualTo(builtText), "WHAT: two builds of the document differ. WHY: a committed copy can only be compared with a build that is the same every time. HOW: sort everything whose order comes from reflection.");
                Assert.That(builtText, Does.Contain("\"openapi\": \"3.0"), "The document must be written as OpenAPI 3.0.");
                Assert.That(builtText, Does.Not.Contain("\r"), "WHAT: the text holds a carriage return. WHY: the committed file uses LF only. HOW: normalise line endings when writing.");
                Assert.That(builtText, Does.EndWith("}\n").And.Not.EndWith("\n\n"), "WHAT: the text does not end in exactly one newline. WHY: the committed file ends in one final newline. HOW: trim and add a single newline.");
            }
        }

        [Test]
        public void Document_lists_paths_operation_tags_parameters_schemas_schema_properties_and_required_lists_in_ordinal_order()
        {
            var document = JsonNode.Parse(builtText)!;

            using (Assert.EnterMultipleScope())
            {
                AssertOrdinal("path", Keys(document["paths"]));
                AssertOrdinal("component schema", Keys(document["components"]?["schemas"]));
                AssertOrdinal("tag", (document["tags"] as JsonArray)?.Select(tag => tag?["name"]?.GetValue<string>() ?? string.Empty).ToList() ?? []);
                Assert.That(OperationsWithUnorderedTags(document), Is.Empty,
                    "WHAT: these operations list their tags in declaration order. WHY: reflection order may change the committed bytes. HOW: sort each operation's tags ordinally.");
                Assert.That(PlacesWithUnorderedRequiredLists(document), Is.Empty,
                    "WHAT: these places in the document list their required names out of ordinal order. WHY: the required list is built from reflection order, which may change the committed bytes. HOW: sort every required list ordinally.");
                Assert.That(SchemasWithUnorderedProperties(document), Is.Empty,
                    "WHAT: these places in the document list their properties in declaration order. WHY: reflection order may change the committed bytes. HOW: sort the properties of every schema, including inline request schemas, ordinally by name.");
                Assert.That(OperationsWithUnorderedParameters(document), Is.Empty,
                    "WHAT: these operations list their parameters in declaration order. WHY: reflection order may change the committed bytes. HOW: sort each parameter list ordinally, by location then name or by name.");
            }
        }

        [Test]
        public void Committed_document_equals_the_document_the_code_builds()
        {
            var path = OpenApiDocumentWriter.CommittedDocumentPath();

            if (OpenApiDocumentWriter.ShouldRegenerate(Environment.GetEnvironmentVariable))
            {
                OpenApiDocumentWriter.Write(path, builtText);
                Assert.Pass("The committed document was rewritten; review and commit it.");
            }

            var committed = File.Exists(path) ? File.ReadAllBytes(path) : null;

            Assert.That(committed, Is.EqualTo(OpenApiDocumentWriter.ToFileBytes(builtText)),
                $"WHAT: {(committed is null ? "Lighthouse.Backend/openapi/v1.json does not exist" : "Lighthouse.Backend/openapi/v1.json differs from the document the code builds")}. WHY: the committed copy is the baseline that clients and the contract check read, so it must describe the code exactly. HOW: run `{OpenApiDocumentWriter.RegenerateCommand}` and commit the file.");
        }

        [TestCase("1", null, true)]
        [TestCase("1", "", true)]
        [TestCase("1", "false", true)]
        [TestCase("1", "true", false)]
        [TestCase("1", "TRUE", false)]
        [TestCase(null, null, false)]
        [TestCase("0", null, false)]
        [TestCase("", null, false)]
        public void Committed_document_is_rewritten_only_when_asked_and_not_on_the_build_server(string? writeSwitch, string? ci, bool expected)
        {
            var environment = new Dictionary<string, string?> { ["LIGHTHOUSE_WRITE_OPENAPI"] = writeSwitch, ["CI"] = ci };

            var rewrites = OpenApiDocumentWriter.ShouldRegenerate(name => environment.GetValueOrDefault(name));

            Assert.That(rewrites, Is.EqualTo(expected),
                "WHAT: the rewrite decision is wrong for this environment. WHY: a build server must never change the committed document, and a developer must be able to. HOW: rewrite only when the switch is 1 and CI is not true.");
        }

        private static List<string> Keys(JsonNode? node) => (node as JsonObject)?.Select(entry => entry.Key).ToList() ?? [];

        private static void AssertOrdinal(string what, List<string> names)
        {
            Assert.That(names, Is.EqualTo(names.Order(StringComparer.Ordinal).ToList()),
                $"WHAT: the {what}s are not in ordinal order. WHY: reflection order may change the committed bytes. HOW: sort the {what}s ordinally in the document.");
        }

        private static List<string> OperationsWithUnorderedTags(JsonNode document)
        {
            var unordered = new List<string>();
            foreach (var path in (document["paths"] as JsonObject) ?? [])
            {
                foreach (var operation in (path.Value as JsonObject) ?? [])
                {
                    var tags = (operation.Value?["tags"] as JsonArray)?.Select(tag => tag?.GetValue<string>() ?? string.Empty).ToList() ?? [];

                    if (!tags.SequenceEqual(tags.Order(StringComparer.Ordinal)))
                    {
                        unordered.Add($"{operation.Key} {path.Key}");
                    }
                }
            }

            return unordered;
        }

        private static List<string> SchemasWithUnorderedProperties(JsonNode document)
        {
            var unordered = new List<string>();
            CollectUnordered(document, "#", "properties", name => Keys(name), unordered);
            return unordered;
        }

        private static List<string> PlacesWithUnorderedRequiredLists(JsonNode document)
        {
            var unordered = new List<string>();
            CollectUnordered(document, "#", "required", RequiredNames, unordered);
            return unordered;
        }

        private static List<string> RequiredNames(JsonNode? node) =>
            (node as JsonArray)?.Select(name => name?.GetValue<string>() ?? string.Empty).ToList() ?? [];

        private static void CollectUnordered(JsonNode? node, string location, string member, Func<JsonNode?, List<string>> namesOf, List<string> unordered)
        {
            if (node is JsonObject obj)
            {
                var names = namesOf(obj[member]);
                if (!names.SequenceEqual(names.Order(StringComparer.Ordinal)))
                {
                    unordered.Add($"{location}/{member}");
                }

                foreach (var entry in obj)
                {
                    CollectUnordered(entry.Value, $"{location}/{entry.Key}", member, namesOf, unordered);
                }
            }
            else if (node is JsonArray array)
            {
                for (var index = 0; index < array.Count; index++)
                {
                    CollectUnordered(array[index], $"{location}/{index}", member, namesOf, unordered);
                }
            }
        }

        private static List<string> OperationsWithUnorderedParameters(JsonNode document)
        {
            var unordered = new List<string>();
            foreach (var path in (document["paths"] as JsonObject) ?? [])
            {
                foreach (var operation in (path.Value as JsonObject) ?? [])
                {
                    var parameters = (operation.Value?["parameters"] as JsonArray)?
                        .Select(parameter => (Location: parameter?["in"]?.GetValue<string>() ?? string.Empty, Name: parameter?["name"]?.GetValue<string>() ?? string.Empty))
                        .ToList() ?? [];

                    var byName = parameters.OrderBy(parameter => parameter.Name, StringComparer.Ordinal).ToList();
                    var byLocationThenName = parameters.OrderBy(parameter => parameter.Location, StringComparer.Ordinal).ThenBy(parameter => parameter.Name, StringComparer.Ordinal).ToList();

                    if (!parameters.SequenceEqual(byName) && !parameters.SequenceEqual(byLocationThenName))
                    {
                        unordered.Add($"{operation.Key} {path.Key}");
                    }
                }
            }

            return unordered;
        }
    }
}
