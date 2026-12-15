using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>A level counts the units whose own level it is, whatever place the level holds.</summary>
    [TestFixture]
    public class LevelUnitCountTest
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task Each_upper_level_counts_the_units_that_sit_on_it()
        {
            using (var scope = harness.NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var jira = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
                jira.Name = "Jira";
                context.WorkTrackingSystemConnections.Add(jira);
                context.SaveChanges();
                context.Portfolios.Add(AnUpperUnit("Checkout Revamp", jira.Id));
                foreach (var name in new[] { "Digital", "Growth" })
                {
                    var program = AnUpperUnit(name, jira.Id);
                    program.PlaceOnUpperLevel(new LevelId(3));
                    context.Portfolios.Add(program);
                }

                context.SaveChanges();
            }

            using var counting = harness.NewScope();
            var count = new LevelUnitCount(counting.ServiceProvider.GetRequiredService<LighthouseAppContext>());

            using var _ = Assert.EnterMultipleScope();
            Assert.That(await count.UnitsOn(LevelId.Portfolio, CancellationToken.None), Is.EqualTo(1),
                "WHAT: level 2 counts other than its one unit. WHY: a unit on level 3 is not on level 2. HOW: count the units whose own level is level 2.");
            Assert.That(await count.UnitsOn(new LevelId(3), CancellationToken.None), Is.EqualTo(2),
                "WHAT: level 3 counts other than its two units. WHY: a level above the second holds units too. HOW: count the units whose own level is level 3.");
            Assert.That(await count.UnitsOn(new LevelId(4), CancellationToken.None), Is.Zero,
                "WHAT: a level without units counts some. HOW: count only the units whose own level it is.");
        }

        private static Portfolio AnUpperUnit(string name, int connection) => new()
        {
            Name = name, WorkTrackingSystemConnectionId = connection, DataRetrievalValue = "project = PAY", WorkItemTypes = ["Epic"],
            ToDoStates = ["To Do"], DoingStates = ["In Progress"], DoneStates = ["Done"],
        };
    }
}
