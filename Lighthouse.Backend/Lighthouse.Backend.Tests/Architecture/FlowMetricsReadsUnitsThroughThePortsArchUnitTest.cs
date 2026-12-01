using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// Flow metrics reads Teams and Portfolios through the unit reader, never through a repository. The scan
    /// covers the whole Flow metrics module, so a handler or query that takes a repository again is named here.
    /// </summary>
    [TestFixture]
    public class FlowMetricsReadsUnitsThroughThePortsArchUnitTest
    {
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
        public void No_flow_metrics_type_reads_a_team_or_portfolio_through_a_repository()
        {
            var dependents = UnitRepositoryRecognition.DependentsIn(ProductionModule.Value, FlowMetricsNamespace());

            Assert.That(
                dependents,
                Is.Empty,
                $"These Flow metrics types still read Teams or Portfolios through a repository: {string.Join(", ", dependents)}. " +
                "A repository hands every caller every member of the Team and Portfolio tables, and a query to build on. " +
                "Make each type take the unit reader instead, with the member that answers what it reads.");
        }

        private static string FlowMetricsNamespace() => $"^{Regex.Escape("Lighthouse.Backend.Modules.FlowMetrics")}(\\.|$)";
    }
}
