using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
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

        [Test]
        public async Task APassStoppedWhileAConnectionIsBeingAskedReportsNothingAndAsksNoFurtherOne()
        {
            AConnectionStored("First");
            AConnectionStored("Second");
            using var stopping = new CancellationTokenSource();
            Connector.Setup(c => c.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                .Callback(stopping.Cancel)
                .ThrowsAsync(new OperationCanceledException());
            var logger = new Mock<ILogger<StaleConnectionHealthPass>>();
            var pass = ActivatorUtilities.CreateInstance<StaleConnectionHealthPass>(Harness.NewScope().ServiceProvider, logger.Object);

            await pass.RefreshStaleVerdictsAsync(stopping.Token);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(logger.Invocations.Where(call => call.Arguments[0] is LogLevel.Warning), Is.Empty);
                Connector.Verify(c => c.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()), Times.Once);
            }
        }
    }
}
