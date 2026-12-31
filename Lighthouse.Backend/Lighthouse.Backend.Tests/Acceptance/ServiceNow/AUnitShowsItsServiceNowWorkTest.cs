using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ServiceNow
{
    /// <summary>
    /// A refresh brings the records of a ServiceNow query into a unit, with the days and the time in state its charts count by.
    /// The connector makes real requests to a ServiceNow that runs in the test.
    /// </summary>
    [TestFixture]
    public class AUnitShowsItsServiceNowWorkTest
    {
        private const string TheFirstRecord = "INC0000001";

        private LocalServiceNowInstance instance = null!;

        private ServicePortHarness harness = null!;

        private LighthouseAppContext database = null!;

        private IWorkTrackingConnector connector = null!;

        private TeamOnItsConnection unit = null!;

        [SetUp]
        public async Task GivenAUnitReadingItsOwnQuery()
        {
            instance = LocalServiceNowInstance.Start();
            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(TimeProvider.System);
                services.AddHttpClient();
                services.AddTrackerIntegration(new ConfigurationBuilder().Build());
            });

            var scope = harness.NewScope().ServiceProvider;
            database = scope.GetRequiredService<LighthouseAppContext>();
            connector = scope.GetRequiredService<IWorkTrackingConnectorFactory>().GetWorkTrackingConnector(WorkTrackingSystems.ServiceNow);

            var team = new Team
            {
                Name = "Service Desk",
                DataRetrievalValue = "assignment_group.name=Service Desk^active=true",
                WorkItemTypes = ["incident"],
                ToDoStates = ["New"],
                DoingStates = ["In Progress"],
                DoneStates = ["Resolved", "Closed"],
                StoredOn = instance.AConnection(),
            };
            database.Add(team);
            await database.SaveChangesAsync();
            unit = team.OnItsConnection();
        }

        [TearDown]
        public void StopTheInstance()
        {
            database.Dispose();
            harness.Dispose();
            instance.Dispose();
        }

        // The first record was closed on the 29th in the time zone of the instance and on the 30th in universal time.
        [Test]
        public async Task EveryRecordInAListedState_ArrivesOnTheUniversalDayItWasFinished()
        {
            await WhenTheUnitIsRefreshed();

            var finished = TheFirstItem();
            using var _ = Assert.EnterMultipleScope();
            Assert.That(database.WorkItems.Count(), Is.EqualTo(4), "There are five records on three pages, and the fifth is in a state this unit does not list.");
            Assert.That(finished?.ClosedDate, Is.EqualTo(new DateTime(2026, 7, 30, 0, 25, 29, DateTimeKind.Utc)));
            Assert.That(finished?.State, Is.EqualTo("Resolved"), "The state is the label people see, not the number behind it.");
        }

        [Test]
        public async Task AnInstanceWithoutStateMetrics_GivesTheTimeInStateFromWhatTwoRefreshesSaw()
        {
            instance.StateOfTheFirstRecord = ("In Progress", "2");
            await WhenTheUnitIsRefreshed();
            instance.StateOfTheFirstRecord = ("Resolved", "6");
            await WhenTheUnitIsRefreshed();

            var item = TheFirstItem();
            using var _ = Assert.EnterMultipleScope();
            Assert.That(item?.State, Is.EqualTo("Resolved"));
            Assert.That(item?.CurrentStateEnteredAt, Is.Not.Null, "The change between the two refreshes is the only sign of when the state was entered.");
        }

        // The record was created on the 1st and picked up on the 29th; the weeks between are waiting, not work.
        [Test]
        public async Task AnInstanceWithStateMetrics_GivesTheStartFromItsOwnHistoryAndIsAskedForAllRecordsAtOnce()
        {
            instance.MeasuresStateSpans = true;
            instance.StateOfTheFirstRecord = ("In Progress", "2");

            await WhenTheUnitIsRefreshed();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(TheFirstItem()?.StartedDate, Is.EqualTo(new DateTime(2026, 7, 29, 9, 0, 0, DateTimeKind.Utc)));
            Assert.That(instance.Requested, Has.Some.Contains("metric_instance").And.Some.Contains("idIN"), "One request per record would make a refresh of 500 records take minutes.");
        }

        private WorkItem? TheFirstItem() => database.WorkItems.SingleOrDefault(item => item.ReferenceId == TheFirstRecord);

        private Task<SyncOutcome> WhenTheUnitIsRefreshed()
            => new WorkItemRefreshTestBuilder()
                .WithConnector(connector)
                .WithWorkItemRepository(new WorkItemRepository(database, Mock.Of<ILogger<WorkItemRepository>>()))
                .WithStateTransitionRepository(new WorkItemStateTransitionRepository(database, Mock.Of<ILogger<WorkItemStateTransitionRepository>>()))
                .BuildTeamRefresh()
                .UpdateWorkItemsForTeam(unit);
    }
}
