using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Refinement.Adapters.Persistence;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.DemoData;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Platform.DemoData
{
    /// <summary>
    /// Loading a demo scenario on an installation that already holds work tracking connections, over the rows of a real
    /// database: every stored connection goes, and the one connection the demo brings is stored in its place.
    /// </summary>
    [TestFixture]
    public class LoadingDemoDataReplacesTheStoredConnectionsTest
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = UnitPorts.NewHarness(AddWhatTheDemoNeeds);

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task Loading_a_demo_scenario_leaves_only_the_demo_connection_where_two_other_connections_were_stored()
        {
            var set = new[]
            {
                new UnitPorts.ConnectionSpec("Payments Jira", WorkTrackingSystems.Jira, [new UnitPorts.OptionSpec("url", "https://payments.example", false)], [], 0),
                new UnitPorts.ConnectionSpec("Billing Jira", WorkTrackingSystems.Jira, [new UnitPorts.OptionSpec("url", "https://billing.example", false)], [], 0),
            };
            await UnitPorts.ConnectionSets.Stored(harness, set);

            using (var scope = harness.NewScope())
            {
                var demoData = scope.ServiceProvider.GetRequiredService<IDemoDataService>();
                await demoData.LoadScenarios(demoData.GetAllScenarios().First());
            }

            using var reading = harness.NewScope();
            var left = await reading.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.AsNoTracking().Select(connection => connection.Name).ToListAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(left, Has.Count.EqualTo(1), "WHAT: loading a demo scenario left a number of connections other than one. WHY: the demo replaces the installation's connections with its own. HOW: remove every stored connection, then add the demo connection and save.");
                Assert.That(left, Does.Not.Contain("Payments Jira").And.Not.Contain("Billing Jira"), "WHAT: a connection stored before the load survived it. WHY: a demo load starts from nothing. HOW: remove every stored connection and save before adding the demo one.");
            }
        }

        private static void AddWhatTheDemoNeeds(IServiceCollection services)
        {
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<ISizingLogRepository, SizingLogRepository>();
            services.AddScoped<IWorkTrackingSystemFactory, WorkTrackingSystemFactory>();
            services.AddScoped<IDemoDataFactory, DemoDataFactory>();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddScoped<IDemoDataService, DemoDataService>();
            services.AddScoped<IDemoLevels, Lighthouse.Backend.Tests.TestDoubles.DemoKeepsTheLevels>();
        }
    }
}
