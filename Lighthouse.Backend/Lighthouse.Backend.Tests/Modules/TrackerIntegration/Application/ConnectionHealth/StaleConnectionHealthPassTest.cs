using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application.ConnectionHealth
{
    [TestFixture]
    public class StaleConnectionHealthPassTest : ConnectionHealthScenario
    {
        [Test]
        public async Task APassAsksEveryConnectionTheReaderReturnsThatHasNoAnswerYet()
        {
            var first = AConnectionStored("First");
            var second = AConnectionStored("Second");

            await ThePassOf(Harness.NewScope()).RefreshStaleVerdictsAsync(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheVerdictStoredFor(first)?.State, Is.EqualTo(ConnectionHealthState.Healthy));
                Assert.That(TheVerdictStoredFor(second)?.State, Is.EqualTo(ConnectionHealthState.Healthy));
                Connector.Verify(c => c.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()), Times.Exactly(2));
            }
        }
    }
}
