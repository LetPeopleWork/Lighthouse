using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application.ConnectionHealth
{
    [TestFixture]
    public class ConnectionHealthCheckTest : ConnectionHealthScenario
    {
        [Test]
        public async Task TestingAConnectionTheReaderFindsRecordsAndAnswersItsHealth()
        {
            var connection = AConnectionStored("Jira Cloud");

            var answer = await TheCheckOf(Harness.NewScope()).TestConnectionAsync(connection.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer?.State, Is.EqualTo(nameof(ConnectionHealthState.Healthy)));
                Assert.That(answer?.ConnectionName, Is.EqualTo("Jira Cloud"));
                Assert.That(TheVerdictStoredFor(connection)?.State, Is.EqualTo(ConnectionHealthState.Healthy));
            }
        }

        [Test]
        public async Task TestingAConnectionTheReaderDoesNotKnowAnswersNothingAndAsksNoTracker()
        {
            var answer = await TheCheckOf(Harness.NewScope()).TestConnectionAsync(12345);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.Null);
                Connector.Verify(c => c.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()), Times.Never);
            }
        }

        [Test]
        public async Task ASecretThisInstanceCannotReadIsNamedAndNeverReachesTheTracker()
        {
            var connection = AConnectionStored("Jira Cloud", secretValue: UnreadableSecret);

            var answer = await TheCheckOf(Harness.NewScope()).TestConnectionAsync(connection.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer?.State, Is.EqualTo(nameof(ConnectionHealthState.AuthenticationFailed)));
                Assert.That(answer?.Message, Does.Contain("ApiToken"));
                Assert.That(answer?.Message, Does.Contain("Enter it again").IgnoreCase);
                Connector.Verify(c => c.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()), Times.Never);
            }
        }
    }
}
