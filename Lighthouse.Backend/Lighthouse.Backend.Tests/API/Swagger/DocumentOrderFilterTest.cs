using Lighthouse.Backend.API.Swagger;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Lighthouse.Backend.Tests.API.Swagger
{
    [TestFixture]
    public class DocumentOrderFilterTest
    {
        private static readonly string[] Sorted = ["a", "b"];
        private static readonly string[] SortedPaths = ["/a", "/b"];
        private static readonly string[] SortedSchemas = ["A", "B"];

        [Test]
        public void Paths_schemas_and_tags_come_out_in_ordinal_order()
        {
            var document = new OpenApiDocument
            {
                Paths = new OpenApiPaths { ["/b"] = new OpenApiPathItem(), ["/a"] = new OpenApiPathItem() },
                Components = new OpenApiComponents { Schemas = new Dictionary<string, IOpenApiSchema> { ["B"] = new OpenApiSchema(), ["A"] = new OpenApiSchema() } },
                Tags = new HashSet<OpenApiTag> { new() { Name = "b" }, new() { Name = "a" } },
            };

            Apply(document);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(document.Paths.Keys, Is.EqualTo(SortedPaths));
                Assert.That(document.Components.Schemas.Keys, Is.EqualTo(SortedSchemas));
                Assert.That(document.Tags.Select(tag => tag.Name), Is.EqualTo(Sorted));
            }
        }

        [Test]
        public void A_document_with_only_a_path_is_accepted()
        {
            var document = new OpenApiDocument { Paths = new OpenApiPaths { ["/a"] = new OpenApiPathItem(), ["/b"] = new OpenApiPathItem { Operations = new Dictionary<HttpMethod, OpenApiOperation> { [HttpMethod.Get] = new OpenApiOperation() } } } };

            Assert.DoesNotThrow(() => Apply(document));
        }

        [Test]
        public void Properties_are_sorted_in_every_schema_a_schema_holds()
        {
            var items = Unsorted();
            var additional = Unsorted();
            var allOf = Unsorted();
            var oneOf = Unsorted();
            var anyOf = Unsorted();
            var root = new OpenApiSchema { Items = items, AdditionalProperties = additional, AllOf = [allOf], OneOf = [oneOf], AnyOf = [anyOf] };

            Apply(DocumentWithSchema(root));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(items.Properties!.Keys, Is.EqualTo(Sorted), "items");
                Assert.That(additional.Properties!.Keys, Is.EqualTo(Sorted), "additionalProperties");
                Assert.That(allOf.Properties!.Keys, Is.EqualTo(Sorted), "allOf");
                Assert.That(oneOf.Properties!.Keys, Is.EqualTo(Sorted), "oneOf");
                Assert.That(anyOf.Properties!.Keys, Is.EqualTo(Sorted), "anyOf");
            }
        }

        [Test]
        public void Properties_are_sorted_in_a_schema_a_property_holds()
        {
            var nested = Unsorted();
            var root = new OpenApiSchema { Properties = new Dictionary<string, IOpenApiSchema> { ["b"] = nested, ["a"] = new OpenApiSchema() } };

            Apply(DocumentWithSchema(root));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(root.Properties.Keys, Is.EqualTo(Sorted));
                Assert.That(nested.Properties!.Keys, Is.EqualTo(Sorted));
            }
        }

        [Test]
        public void Required_names_are_sorted_ordinally()
        {
            var root = new OpenApiSchema { Required = new HashSet<string> { "b", "a" } };

            Apply(DocumentWithSchema(root));

            Assert.That(root.Required, Is.EqualTo(Sorted));
        }

        [Test]
        public void Parameters_are_sorted_by_place_then_name_and_their_schemas_are_sorted()
        {
            var pathSchema = Unsorted();
            var operationSchema = Unsorted();
            var pathItem = new OpenApiPathItem
            {
                Parameters = [QueryParameter("b", pathSchema), QueryParameter("a", new OpenApiSchema())],
                Operations = new Dictionary<HttpMethod, OpenApiOperation>
                {
                    [HttpMethod.Get] = new OpenApiOperation { Parameters = [QueryParameter("b", operationSchema), QueryParameter("a", new OpenApiSchema())] },
                },
            };

            Apply(new OpenApiDocument { Paths = new OpenApiPaths { ["/x"] = pathItem } });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(pathItem.Parameters.Select(parameter => parameter.Name), Is.EqualTo(Sorted), "path level");
                Assert.That(pathItem.Operations[HttpMethod.Get].Parameters!.Select(parameter => parameter.Name), Is.EqualTo(Sorted), "operation level");
                Assert.That(pathSchema.Properties!.Keys, Is.EqualTo(Sorted), "path level schema");
                Assert.That(operationSchema.Properties!.Keys, Is.EqualTo(Sorted), "operation level schema");
            }
        }

        [Test]
        public void A_single_parameter_is_left_in_place()
        {
            var only = QueryParameter("b", new OpenApiSchema());
            var pathItem = new OpenApiPathItem { Parameters = [only] };

            Apply(new OpenApiDocument { Paths = new OpenApiPaths { ["/x"] = pathItem } });

            Assert.That(pathItem.Parameters, Is.EqualTo(new[] { only }));
        }

        [Test]
        public void Request_and_answer_bodies_have_their_schema_properties_sorted()
        {
            var requestSchema = Unsorted();
            var answerSchema = Unsorted();
            var operation = new OpenApiOperation
            {
                RequestBody = new OpenApiRequestBody { Content = new Dictionary<string, IOpenApiMediaType> { ["application/json"] = new OpenApiMediaType { Schema = requestSchema } } },
                Responses = new OpenApiResponses { ["200"] = new OpenApiResponse { Content = new Dictionary<string, IOpenApiMediaType> { ["application/json"] = new OpenApiMediaType { Schema = answerSchema } } } },
            };
            var pathItem = new OpenApiPathItem { Operations = new Dictionary<HttpMethod, OpenApiOperation> { [HttpMethod.Post] = operation } };

            Apply(new OpenApiDocument { Paths = new OpenApiPaths { ["/x"] = pathItem } });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(requestSchema.Properties!.Keys, Is.EqualTo(Sorted), "request body");
                Assert.That(answerSchema.Properties!.Keys, Is.EqualTo(Sorted), "answer body");
            }
        }

        [Test]
        public void A_schema_that_refers_to_itself_is_visited_once()
        {
            var root = Unsorted();
            root.Items = root;

            Assert.DoesNotThrow(() => Apply(DocumentWithSchema(root)));
            Assert.That(root.Properties!.Keys, Is.EqualTo(Sorted));
        }

        private static void Apply(OpenApiDocument document)
        {
            new DocumentOrderFilter().Apply(document, new DocumentFilterContext([], null!, new SchemaRepository()));
        }

        private static OpenApiDocument DocumentWithSchema(OpenApiSchema schema)
        {
            return new OpenApiDocument
            {
                Paths = new OpenApiPaths(),
                Components = new OpenApiComponents { Schemas = new Dictionary<string, IOpenApiSchema> { ["Root"] = schema } },
            };
        }

        private static OpenApiParameter QueryParameter(string name, OpenApiSchema schema)
        {
            return new OpenApiParameter { Name = name, In = ParameterLocation.Query, Schema = schema };
        }

        private static OpenApiSchema Unsorted()
        {
            return new OpenApiSchema { Properties = new Dictionary<string, IOpenApiSchema> { ["b"] = new OpenApiSchema(), ["a"] = new OpenApiSchema() } };
        }
    }
}
