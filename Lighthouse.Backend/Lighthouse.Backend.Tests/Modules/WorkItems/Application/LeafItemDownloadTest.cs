using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    [TestFixture]
    public class LeafItemDownloadTest
    {
        [TestCase(0, null)]
        [TestCase(2, "Checkout: 2 items cannot be read, so what is stored of them stays as it is: LH1-1 (no title), LH1-2 (no title)")]
        [TestCase(20, "LH1-19 (no title), LH1-20 (no title)")]
        [TestCase(21, "LH1-19 (no title), LH1-20 (no title) and 1 more")]
        public async Task ItemsThatCannotBeRead_AreNamedInOneWarningUpToTwenty(int unreadable, string? endOfTheWarning)
        {
            var log = new Mock<ILogger>();
            log.Setup(logger => logger.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
            var refresh = new WorkItemRefreshTestBuilder().WithConnector(AConnectorThatCannotRead(unreadable)).WithLogger(log.Object).BuildTeamRefresh();

            await refresh.UpdateWorkItemsForTeam(new Team { Id = 7, Name = "Checkout", StoredOn = new WorkTrackingSystemConnection() }.OnItsConnection());

            var warnings = log.Invocations
                .Where(call => call.Method.Name == nameof(ILogger.Log) && call.Arguments[0] is LogLevel.Warning)
                .Select(call => call.Arguments[2].ToString());
            Assert.That(warnings, endOfTheWarning is null ? Is.Empty : Has.Exactly(1).Items.And.All.EndsWith(endOfTheWarning));
        }

        private static IWorkTrackingConnector AConnectorThatCannotRead(int items)
        {
            var connector = new Mock<IWorkTrackingConnector>();
            connector.As<IUnreadableItemSource>()
                .Setup(source => source.ReadLeafItems(It.IsAny<TeamOnItsConnection>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LeafItemRead([], new HashSet<string>(), [.. Enumerable.Range(1, items).Select(number => new UnreadableItem($"LH1-{number}", "no title"))], []));
            return connector.Object;
        }
    }
}
