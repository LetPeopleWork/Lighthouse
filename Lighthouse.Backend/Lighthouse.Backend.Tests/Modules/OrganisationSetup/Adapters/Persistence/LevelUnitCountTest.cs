using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>The Portfolios are the units of the level above the Teams; a level with another key holds none.</summary>
    [TestFixture]
    public class LevelUnitCountTest
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task The_Portfolios_are_counted_on_the_level_above_and_on_no_level_with_another_key()
        {
            using (var scope = harness.NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var jira = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
                jira.Name = "Jira";
                context.WorkTrackingSystemConnections.Add(jira);
                context.SaveChanges();
                context.Portfolios.Add(new Portfolio
                {
                    Name = "Checkout Revamp", WorkTrackingSystemConnectionId = jira.Id, DataRetrievalValue = "project = PAY", WorkItemTypes = ["Epic"],
                    ToDoStates = ["To Do"], DoingStates = ["In Progress"], DoneStates = ["Done"],
                });
                context.SaveChanges();
            }

            using var counting = harness.NewScope();
            var count = new LevelUnitCount(counting.ServiceProvider.GetRequiredService<LighthouseAppContext>());

            using var _ = Assert.EnterMultipleScope();
            Assert.That(await count.UnitsOn(LevelId.Portfolio, CancellationToken.None), Is.EqualTo(1));
            Assert.That(await count.UnitsOn(new LevelId("Program"), CancellationToken.None), Is.Zero);
        }
    }
}
