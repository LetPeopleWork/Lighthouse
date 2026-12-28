using System.Text.RegularExpressions;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Promises.Application.Policies;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Platform.DemoData;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// Reports, Refinement, Promises, the demo data, the update queue naming, the feature list owners, the category
    /// list seeder and the three Delivery controllers read Teams and Portfolios through the unit reader (and the demo
    /// data writes them through the unit store), never through a repository. The scan runs over the namespaces these
    /// types live in and keeps the answers about these types, so a sibling that another change moves is not named here.
    /// </summary>
    [TestFixture]
    public class OtherModulesReadUnitsThroughThePortsArchUnitTest
    {
        private static readonly Type[] TypesThatReadUnits =
        [
            typeof(ReportOwnerLookup),
            typeof(LeafUnitReportMetricSeries),
            typeof(UpperUnitReportMetricSeries),
            typeof(RefinementViewQuery),
            typeof(SizingLogCommands),
            typeof(SizingLogQuery),
            typeof(DeliveryForecastPublishingHandler),
            typeof(UpdateTaskNaming),
            typeof(DemoDataService),
            typeof(DemoScenarios),
            typeof(DemoDataClearance),
            typeof(DemoUnits),
            typeof(DemoDeliveries),
            typeof(DemoVotes),
            typeof(FeatureListOwners),
            typeof(CategoryListNormalisationSeeder),
            typeof(DeliveriesController),
            typeof(DeliveryRulesController),
            typeof(DeliverySourcesController),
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
        public void No_report_refinement_promise_platform_seeding_or_delivery_type_reads_a_team_or_portfolio_through_a_repository()
        {
            var named = TypesThatReadUnits.Select(type => type.FullName!).ToHashSet(StringComparer.Ordinal);

            var dependents = UnitRepositoryRecognition.DependentsIn(ProductionModule.Value, NamespacesOfTheTypes())
                .Where(typeName => named.Contains(typeName.Split('+')[0]))
                .ToList();

            Assert.That(
                dependents,
                Is.Empty,
                $"These types still read Teams or Portfolios through a repository: {string.Join(", ", dependents)}. " +
                "A repository hands every caller every member of the Team and Portfolio tables, and a query to build on. " +
                "Make each type take the unit reader instead (the unit store for the demo data), with the member that answers what it reads.");
        }

        private static string NamespacesOfTheTypes()
        {
            var namespaces = TypesThatReadUnits.Select(type => Regex.Escape(type.Namespace!)).Distinct(StringComparer.Ordinal);

            return $"^({string.Join("|", namespaces)})$";
        }
    }
}
