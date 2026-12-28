using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Background;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Tests.Architecture.SmallTablePorts;
using Lighthouse.Backend.Tests.TestHelpers;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.ConnectionPorts
{
    /// <summary>
    /// Connection health, OAuth, the forecast updater and the two demo backfill handlers only read work tracking
    /// connections, so they ask the connection reader and never a repository.
    /// None of these types depends on the connection repository, whether as a constructor parameter, a field
    /// or a generic argument inside a method body (the forecast updater resolves it from its scope).
    /// </summary>
    [TestFixture]
    public class ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest
    {
        private const string TheFiveNamespaces =
            @"^Lighthouse\.Backend\.Modules\.(TrackerIntegration\.Application\.(ConnectionHealth|OAuth)|Forecasting\.Adapters\.Background|FlowMetrics\.Application(\.Policies)?)$";

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        [OneTimeTearDown]
        public void DisposeModule()
        {
            if (ProductionModule.IsValueCreated)
            {
                ProductionModule.Value.Dispose();
            }
        }

        [TestCase(typeof(ConnectionHealthQuery))]
        [TestCase(typeof(ConnectionHealthCheck))]
        [TestCase(typeof(StaleConnectionHealthPass))]
        [TestCase(typeof(OAuthSignIn))]
        [TestCase(typeof(OAuthCallbackAddress))]
        [TestCase(typeof(StoredOAuthGrant))]
        [TestCase(typeof(FreshOAuthToken))]
        [TestCase(typeof(SignInConnections))]
        [TestCase(typeof(ForecastUpdater))]
        [TestCase(typeof(DemoBlockedHistoryBackfillHandler))]
        [TestCase(typeof(DemoPercentilesBackfillHandler))]
        [TestCase(typeof(DemoBlockedHistory))]
        public void A_service_that_only_reads_connections_does_not_reach_them_through_a_repository(Type reader)
        {
            var dependents = SmallTablePortsRule.TypesDependingOnRepository(ProductionModule.Value, TheFiveNamespaces, typeof(WorkTrackingSystemConnection))
                .Where(name => name == reader.FullName || name.StartsWith(reader.FullName + "+", StringComparison.Ordinal))
                .ToList();

            Assert.That(
                dependents,
                Is.Empty,
                $"WHAT: {reader.Name} still reads connections through a repository ({string.Join(", ", dependents)}). " +
                "WHY: a repository hands every caller every member of the connection table and a query to build on, while this type only needs to look connections up. " +
                "HOW: take the connection reader (Find, All) instead, and resolve it from the scope where the repository is resolved today.");
        }
    }
}
