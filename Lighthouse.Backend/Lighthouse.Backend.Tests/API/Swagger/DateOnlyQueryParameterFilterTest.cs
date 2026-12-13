using Lighthouse.Backend.API.Swagger;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Lighthouse.Backend.Tests.API.Swagger
{
    [TestFixture]
    public class DateOnlyQueryParameterFilterTest
    {
        [TestCase("startDate", typeof(DateTime))]
        [TestCase("date", typeof(DateTime))]
        [TestCase("asOfDate", typeof(DateTime?))]
        public void A_date_named_query_parameter_of_a_date_time_is_described_as_a_date(string name, Type type)
        {
            var schema = DateTimeSchema();

            Apply(Operation(Parameter(name, schema)), Description(name, type, BindingSource.Query));

            Assert.That(schema.Format, Is.EqualTo("date"));
        }

        [Test]
        public void A_query_parameter_not_named_like_a_day_keeps_its_date_time()
        {
            var schema = DateTimeSchema();

            Apply(Operation(Parameter("modifiedSince", schema)), Description("modifiedSince", typeof(DateTime), BindingSource.Query));

            Assert.That(schema.Format, Is.EqualTo("date-time"));
        }

        [Test]
        public void A_date_named_parameter_outside_the_query_keeps_its_date_time()
        {
            var schema = DateTimeSchema();

            Apply(Operation(Parameter("startDate", schema)), Description("startDate", typeof(DateTime), BindingSource.Path));

            Assert.That(schema.Format, Is.EqualTo("date-time"));
        }

        [Test]
        public void A_date_named_query_parameter_that_is_not_a_date_time_is_left_alone()
        {
            var schema = new OpenApiSchema { Type = JsonSchemaType.String };

            Apply(Operation(Parameter("startDate", schema)), Description("startDate", typeof(string), BindingSource.Query));

            Assert.That(schema.Format, Is.Null);
        }

        [Test]
        public void An_operation_without_parameters_is_accepted()
        {
            Assert.DoesNotThrow(() => Apply(new OpenApiOperation { Parameters = null }, Description("startDate", typeof(DateTime), BindingSource.Query)));
        }

        private static OpenApiSchema DateTimeSchema() => new() { Type = JsonSchemaType.String, Format = "date-time" };

        private static OpenApiParameter Parameter(string name, OpenApiSchema schema) => new() { Name = name, In = ParameterLocation.Query, Schema = schema };

        private static OpenApiOperation Operation(OpenApiParameter parameter) => new() { Parameters = [parameter] };

        private static ApiDescription Description(string name, Type type, BindingSource source)
        {
            var description = new ApiDescription();
            description.ParameterDescriptions.Add(new ApiParameterDescription { Name = name, Type = type, Source = source });
            return description;
        }

        private static void Apply(OpenApiOperation operation, ApiDescription description)
        {
            new DateOnlyQueryParameterFilter().Apply(operation, new OperationFilterContext(description, null!, new SchemaRepository(), new OpenApiDocument(), null!));
        }
    }
}
