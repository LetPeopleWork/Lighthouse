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
        private static readonly string[] DateNamedParameters = ["asOfDate", "date", "endDate", "startDate"];
        private static readonly string[] BlockedItemsPaths = ["/api/v1/teams/{teamId}/metrics/blockedItemsAtDate", "/api/v1/portfolios/{portfolioId}/metrics/blockedItemsAtDate"];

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
        public void Every_day_only_date_time_query_parameter_is_described_as_a_date()
        {
            var named = dateTimeQueryParameters.Where(parameter => parameter.Name.EndsWith("Date", StringComparison.Ordinal) || parameter.Name == "date").ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(named.Select(parameter => parameter.Name).Distinct().Order(), Is.EqualTo(DateNamedParameters),
                    "WHAT: the date-named DateTime query parameters of the document are not startDate, endDate, asOfDate and date. WHY: the check covers the whole population of such parameters. HOW: keep these parameters in the document.");
                Assert.That(named.Where(parameter => parameter.Format != "date").Select(parameter => $"{parameter.Method} {parameter.Path} {parameter.Name}={parameter.Format}"), Is.Empty,
                    "WHAT: these operations still describe a date-named parameter as a date-time. WHY: the application reads only the day. HOW: register an operation filter that sets format date on DateTime and nullable DateTime query parameters whose name ends in Date or is date.");
            }
        }

        [Test]
        public void Blocked_items_at_a_date_describes_its_date_parameter_as_a_date_for_a_leaf_unit_and_an_upper_unit()
        {
            var parameters = dateTimeQueryParameters.Where(parameter => BlockedItemsPaths.Contains(parameter.Path) && parameter.Method == "get").ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(parameters.Select(parameter => parameter.Path + " " + parameter.Name), Is.EquivalentTo(BlockedItemsPaths.Select(path => path + " date")),
                    "WHAT: the blocked items at a date operations do not list one date query parameter each. WHY: the check names both operations. HOW: keep both operations in the document.");
                Assert.That(parameters.Select(parameter => parameter.Format), Is.All.EqualTo("date"),
                    "WHAT: the date parameter of blocked items at a date is not format date. WHY: it is a day-only value, so a client must send a day. HOW: set format date on DateTime query parameters named date or ending in Date.");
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
