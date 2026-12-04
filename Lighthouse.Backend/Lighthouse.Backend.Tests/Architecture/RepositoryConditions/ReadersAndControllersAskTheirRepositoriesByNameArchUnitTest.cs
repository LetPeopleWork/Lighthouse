using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Mono.Cecil;
using static Lighthouse.Backend.Tests.Architecture.RepositoryConditions.RepositoryConditionCallRule;

namespace Lighthouse.Backend.Tests.Architecture.RepositoryConditions
{
    /// <summary>
    /// The refinement list, the write-back trigger, the connection health check and the feature, team metrics and
    /// portfolio metrics controllers read through reads their repositories name, such as the work items of a team
    /// or the health verdict of a connection. None of them hands a repository a condition to run, so each query on
    /// a table has one owner: the repository of that table.
    /// </summary>
    [TestFixture]
    public class ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest
    {
        private static readonly HashSet<string> TypesThatReadByName =
        [
            typeof(RefinementList).FullName!,
            typeof(WriteBackTriggerService).FullName!,
            typeof(ConnectionHealthService).FullName!,
            typeof(FeaturesController).FullName!,
            typeof(TeamMetricsController).FullName!,
            typeof(PortfolioMetricsController).FullName!,
        ];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(FeaturesController).Assembly));

        [OneTimeTearDown]
        public void DisposeModule()
        {
            if (ProductionModule.IsValueCreated)
            {
                ProductionModule.Value.Dispose();
            }
        }

        [Test]
        public void No_reader_or_metrics_controller_asks_a_repository_for_a_condition()
        {
            var calls = CallsIn(ProductionModule.Value, ConditionMembers.OfTheRepositories, type => TypesThatReadByName.Contains(type.FullName));

            Assert.That(
                calls,
                Is.Empty,
                $"These types still ask a repository for a condition: {string.Join("; ", calls)}. " +
                "A condition handed to a repository puts a query on its table outside the repository that owns the table, so the includes, order and tracking of that read have two owners. " +
                "Give the repository of the entity a read named for what the caller asks, declare it on the role port, and call that read instead.");
        }
    }
}
