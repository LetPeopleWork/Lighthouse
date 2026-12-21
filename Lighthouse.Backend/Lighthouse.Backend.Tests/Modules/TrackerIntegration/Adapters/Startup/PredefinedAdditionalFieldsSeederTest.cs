using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Startup;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Startup
{
    /// <summary>The start-up step stores the predefined fields a tracker contributes on connections that lack them, once, and writes nothing when nothing is missing.</summary>
    [TestFixture]
    public class PredefinedAdditionalFieldsSeederTest
    {
        private static readonly int[] TheConnectionsAroundTheFailingOne = [1, 3];

        private Mock<IConnectionReader> reader = null!;
        private Mock<IConnectionStore> store = null!;
        private Mock<IPredefinedAdditionalFields> predefined = null!;

        [SetUp]
        public void SetUp()
        {
            reader = new Mock<IConnectionReader>();
            store = new Mock<IConnectionStore>();
            store.Setup(x => x.SaveChanges()).Returns(Task.CompletedTask);
            predefined = new Mock<IPredefinedAdditionalFields>();
            predefined.Setup(x => x.For(It.Is<WorkTrackingSystemConnection>(connection => connection.WorkTrackingSystem == WorkTrackingSystems.Jira)))
                .Returns([new AdditionalFieldDefinition { DisplayName = "Flagged", Reference = "customfield_1", IsPredefined = true }]);
            predefined.Setup(x => x.For(It.Is<WorkTrackingSystemConnection>(connection => connection.WorkTrackingSystem == WorkTrackingSystems.Csv))).Returns([]);
        }

        [Test]
        public async Task A_stored_connection_without_its_predefined_field_gets_it_once_and_is_saved_once()
        {
            var legacy = AConnection(1, WorkTrackingSystems.Jira);
            var csv = AConnection(2, WorkTrackingSystems.Csv);
            reader.Setup(x => x.All()).Returns([legacy, csv]);

            await Subject().Seed();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(legacy.AdditionalFieldDefinitions.Single().IsPredefined, Is.True);
                Assert.That(csv.AdditionalFieldDefinitions, Is.Empty);
            }

            store.Verify(x => x.Update(legacy), Times.Once);
            store.Verify(x => x.Update(csv), Times.Never);
            store.Verify(x => x.SaveChanges(), Times.Once);
        }

        [Test]
        public async Task A_second_run_writes_nothing()
        {
            var legacy = AConnection(1, WorkTrackingSystems.Jira);
            reader.Setup(x => x.All()).Returns([legacy]);
            await Subject().Seed();
            store.Invocations.Clear();

            await Subject().Seed();

            store.VerifyNoOtherCalls();
            Assert.That(legacy.AdditionalFieldDefinitions, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task A_connection_whose_tracker_cannot_be_resolved_does_not_keep_the_others_from_being_stored()
        {
            var broken = AConnection(1, WorkTrackingSystems.Linear);
            var legacy = AConnection(2, WorkTrackingSystems.Jira);
            predefined.Setup(x => x.For(broken)).Throws<InvalidOperationException>();
            reader.Setup(x => x.All()).Returns([broken, legacy]);

            await Subject().Seed();

            store.Verify(x => x.Update(legacy), Times.Once);
            store.Verify(x => x.Update(broken), Times.Never);
        }

        [Test]
        public async Task A_connection_whose_save_fails_does_not_keep_the_others_from_being_stored()
        {
            var first = AConnection(1, WorkTrackingSystems.Jira);
            var second = AConnection(2, WorkTrackingSystems.Jira);
            var third = AConnection(3, WorkTrackingSystems.Jira);
            reader.Setup(x => x.All()).Returns([first, second, third]);
            var saved = new List<int>();
            WorkTrackingSystemConnection? updating = null;
            store.Setup(x => x.Update(It.IsAny<WorkTrackingSystemConnection>())).Callback<WorkTrackingSystemConnection>(connection => updating = connection);
            store.Setup(x => x.SaveChanges()).Returns(() =>
            {
                if (updating == second)
                {
                    throw new InvalidOperationException("database is down");
                }

                saved.Add(updating!.Id);
                return Task.CompletedTask;
            });

            await Subject().Seed();

            Assert.That(saved, Is.EqualTo(TheConnectionsAroundTheFailingOne));
        }

        [Test]
        public async Task A_save_that_fails_does_not_stop_the_host_from_starting()
        {
            reader.Setup(x => x.All()).Returns([AConnection(1, WorkTrackingSystems.Jira)]);
            store.Setup(x => x.SaveChanges()).ThrowsAsync(new InvalidOperationException("database is down"));

            await Assert.DoesNotThrowAsync(async () => await Subject().Seed());
        }

        [Test]
        public async Task A_save_that_fails_is_logged_with_the_connection_so_it_can_be_found()
        {
            reader.Setup(x => x.All()).Returns([AConnection(7, WorkTrackingSystems.Jira)]);
            store.Setup(x => x.SaveChanges()).ThrowsAsync(new InvalidOperationException("database is down"));
            var logger = new Mock<ILogger<PredefinedAdditionalFieldsSeeder>>();

            await new PredefinedAdditionalFieldsSeeder(reader.Object, store.Object, predefined.Object, logger.Object).Seed();

            logger.Verify(x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("connection 7 could not be stored")),
                It.IsAny<InvalidOperationException>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
        }

        private PredefinedAdditionalFieldsSeeder Subject()
            => new(reader.Object, store.Object, predefined.Object, NullLogger<PredefinedAdditionalFieldsSeeder>.Instance);

        private static WorkTrackingSystemConnection AConnection(int id, WorkTrackingSystems system)
            => new() { Id = id, Name = $"Connection {id}", WorkTrackingSystem = system };
    }
}
