using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.Swagger;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.Swagger;

namespace Lighthouse.Backend.Tests.API.Swagger
{
    [TestFixture]
    public class OpenApiDateParameterTest
    {
        private const string LeafUnitThroughputPath = "/api/v1/teams/{teamId}/metrics/throughput";

        private static readonly string[] ThroughputDates = ["startDate", "endDate"];
        private static readonly string[] DateNamedParameters = ["asOfDate", "endDate", "startDate"];
        private static readonly string[] OtherParameters = ["date"];

        private JsonNode document = null!;
        private List<DateQueryParameter> dateTimeQueryParameters = null!;

        [OneTimeSetUp]
        public void BuildTheDocumentOnce()
        {
            using var services = BuildServices();
            var swagger = services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
            document = JsonNode.Parse(swagger.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_0).GetAwaiter().GetResult())!;

            dateTimeQueryParameters = services.GetRequiredService<IApiDescriptionGroupCollectionProvider>().ApiDescriptionGroups.Items
                .SelectMany(group => group.Items)
                .Where(description => description.HttpMethod is not null)
                .SelectMany(description => description.ParameterDescriptions
                    .Where(parameter => parameter.Source.Id == "Query" && IsDateTime(parameter.Type))
                    .Select(parameter => new DateQueryParameter("/" + description.RelativePath!.Replace(":int", string.Empty, StringComparison.Ordinal), description.HttpMethod!.ToLowerInvariant(), parameter.Name, FormatInDocument(description, parameter))))
                .Where(parameter => parameter.Format is not null)
                .ToList();
        }

        [Test]
        public void Leaf_unit_throughput_start_and_end_date_are_described_as_dates()
        {
            var parameters = dateTimeQueryParameters.Where(parameter => parameter.Path == LeafUnitThroughputPath && parameter.Method == "get").ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(parameters.Select(parameter => parameter.Name), Is.EquivalentTo(ThroughputDates),
                    "WHAT: the leaf unit throughput operation does not list startDate and endDate as date-time query parameters. WHY: the check names this operation explicitly. HOW: keep the operation in the document with both parameters.");
                Assert.That(parameters.Select(parameter => parameter.Format), Is.All.EqualTo("date"),
                    "WHAT: leaf unit throughput startDate/endDate are not format date. WHY: a client then sends a full time where the application reads a day. HOW: set format date on DateTime query parameters whose name ends in Date.");
            }
        }

        [Test]
        public void Every_date_time_query_parameter_named_like_a_date_is_described_as_a_date()
        {
            var named = dateTimeQueryParameters.Where(parameter => parameter.Name.EndsWith("Date", StringComparison.Ordinal)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(named.Select(parameter => parameter.Name).Distinct().Order(), Is.EqualTo(DateNamedParameters),
                    "WHAT: the date-named DateTime query parameters of the document are not startDate, endDate and asOfDate. WHY: the check covers the whole population of such parameters. HOW: keep these parameters in the document.");
                Assert.That(named.Where(parameter => parameter.Format != "date").Select(parameter => $"{parameter.Method} {parameter.Path} {parameter.Name}={parameter.Format}"), Is.Empty,
                    "WHAT: these operations still describe a date-named parameter as a date-time. WHY: the application reads only the day. HOW: register an operation filter that sets format date on DateTime and nullable DateTime query parameters whose name ends in Date.");
            }
        }

        [Test]
        public void Date_time_query_parameter_not_named_like_a_date_keeps_date_time()
        {
            var others = dateTimeQueryParameters.Where(parameter => !parameter.Name.EndsWith("Date", StringComparison.Ordinal)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(others.Select(parameter => parameter.Name).Distinct(), Is.EqualTo(OtherParameters),
                    "WHAT: the DateTime query parameters not ending in Date are not just 'date' (blocked items at a date). WHY: the check needs at least one parameter that must stay a date-time. HOW: keep the operation in the document.");
                Assert.That(others.Where(parameter => parameter.Format != "date-time").Select(parameter => $"{parameter.Method} {parameter.Path} {parameter.Name}={parameter.Format}"), Is.Empty,
                    "WHAT: a DateTime query parameter whose name does not end in Date lost date-time. WHY: only parameters named like a date are meant to change. HOW: restrict the filter to names ending in Date.");
            }
        }

        private string? FormatInDocument(ApiDescription description, ApiParameterDescription parameter)
        {
            var path = "/" + description.RelativePath!.Replace(":int", string.Empty, StringComparison.Ordinal);
            var parameters = document["paths"]?[path]?[description.HttpMethod!.ToLowerInvariant()]?["parameters"] as JsonArray;
            var match = parameters?.FirstOrDefault(item => item?["name"]?.GetValue<string>() == parameter.Name && item["in"]?.GetValue<string>() == "query");
            return match?["schema"]?["format"]?.GetValue<string>();
        }

        private static bool IsDateTime(Type? type)
        {
            return type == typeof(DateTime) || type == typeof(DateTime?);
        }

        private static ServiceProvider BuildServices()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddRouting();
            var environment = new DocumentOnlyHostEnvironment();
            services.AddSingleton<IWebHostEnvironment>(environment);
            services.AddSingleton<IHostEnvironment>(environment);

            services.AddControllers().AddApplicationPart(typeof(VersionController).Assembly).AddApiDocument();

            return services.BuildServiceProvider();
        }

        private sealed record DateQueryParameter(string Path, string Method, string Name, string? Format);

        private sealed class DocumentOnlyHostEnvironment : IWebHostEnvironment
        {
            public string ApplicationName { get; set; } = "Lighthouse";
            public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
            public string WebRootPath { get; set; } = string.Empty;
            public string EnvironmentName { get; set; } = Environments.Development;
            public string ContentRootPath { get; set; } = string.Empty;
            public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        }
    }
}
