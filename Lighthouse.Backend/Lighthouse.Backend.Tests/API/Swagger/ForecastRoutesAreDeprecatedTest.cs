using System.Text.Json.Nodes;

namespace Lighthouse.Backend.Tests.API.Swagger
{
    /// <summary>
    /// What the API description tells a client about the forecast addresses: all six are deprecated, because the GraphQL
    /// schema answers and does the same. It builds the description from the code and starts no host.
    /// </summary>
    [TestFixture]
    public class ForecastRoutesAreDeprecatedTest
    {
        private static readonly string[] ForecastOperations =
        [
            "POST /api/v1/Forecast/backtest/{teamId}",
            "POST /api/v1/Forecast/itemprediction/{id}",
            "POST /api/v1/Forecast/manual/{id}",
            "POST /api/v1/Forecast/update-portfolios-for-team/{teamId}",
            "POST /api/v1/Forecast/update/{id}",
            "POST /api/v1/forecast/reality-check/{teamId}",
        ];

        [Test]
        public void All_six_forecast_addresses_are_marked_deprecated()
        {
            var paths = JsonNode.Parse(OpenApiDocumentWriter.BuildDocumentText())!["paths"]!.AsObject();
            var forecasts = paths
                .Where(path => path.Key.Split('/').Contains("forecast", StringComparer.OrdinalIgnoreCase))
                .SelectMany(path => path.Value!.AsObject().Select(operation => (
                    Name: $"{operation.Key.ToUpperInvariant()} {path.Key}",
                    IsDeprecated: operation.Value?["deprecated"]?.GetValue<bool>() == true)))
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forecasts.Select(operation => operation.Name), Is.EquivalentTo(ForecastOperations),
                    "WHAT: the description lists other forecast addresses. WHY: they stay as they were until REST goes, and a new forecast is offered over GraphQL only. HOW: keep the six addresses and add none.");
                Assert.That(forecasts.Where(operation => !operation.IsDeprecated).Select(operation => operation.Name), Is.Empty,
                    "WHAT: these forecast addresses are not marked deprecated. WHY: a client learns from the description to move to GraphQL. HOW: mark each of these actions as replaced by GraphQL.");
            }
        }
    }
}
