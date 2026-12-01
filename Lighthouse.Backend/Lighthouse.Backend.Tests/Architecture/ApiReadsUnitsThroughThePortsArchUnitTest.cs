using System.Text.RegularExpressions;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The Team, Portfolio, Demo, Forecast, Reality Check, Suggestions and metrics controllers, with the helpers they
    /// share, read and write Teams and Portfolios through the unit reader and the unit store, never through a
    /// repository. The scan keeps the answers about these types, so a sibling that another change moves is not named here.
    /// </summary>
    [TestFixture]
    public class ApiReadsUnitsThroughThePortsArchUnitTest
    {
        private static readonly Type[] TypesThatReadUnits =
        [
            typeof(TeamController),
            typeof(TeamsController),
            typeof(PortfolioController),
            typeof(PortfoliosController),
            typeof(DemoController),
            typeof(ForecastController),
            typeof(ForecastRealityCheckController),
            typeof(SuggestionsController),
            typeof(TeamMetricsController),
            typeof(PortfolioMetricsController),
            typeof(TeamFeatureSizeMetricsController),
            typeof(PortfolioExtensions),
            typeof(ApiHelpers),
        ];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        [OneTimeTearDown]
        public void DisposeModule()
        {
            if (ProductionModule.IsValueCreated)
            {
                ProductionModule.Value.Dispose();
            }
        }

        [Test]
        public void No_team_portfolio_demo_forecast_suggestion_or_metrics_controller_reads_a_team_or_portfolio_through_a_repository()
        {
            var named = TypesThatReadUnits.Select(type => type.FullName!).ToHashSet(StringComparer.Ordinal);

            var dependents = UnitRepositoryRecognition.DependentsIn(ProductionModule.Value, $"^({Regex.Escape(typeof(ApiHelpers).Namespace!)}|{Regex.Escape(typeof(PortfolioExtensions).Namespace!)})$")
                .Where(typeName => named.Contains(typeName.Split('+')[0]))
                .ToList();

            Assert.That(
                dependents,
                Is.Empty,
                $"These API types still read or write Teams or Portfolios through a repository: {string.Join(", ", dependents)}. " +
                "A repository hands every caller every member of the Team and Portfolio tables, and a query to build on. " +
                "Make each type take the unit reader (the unit store for a write) instead, with the member that answers what it reads or writes.");
        }
    }
}
