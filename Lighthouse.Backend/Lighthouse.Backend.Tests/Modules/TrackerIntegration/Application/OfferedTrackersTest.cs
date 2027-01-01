using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Host;
using Microsoft.Extensions.Configuration;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application
{
    [TestFixture]
    public class OfferedTrackersTest
    {
        private static readonly WorkTrackingSystems[] FinishedTrackers =
            [WorkTrackingSystems.AzureDevOps, WorkTrackingSystems.Jira, WorkTrackingSystems.Linear, WorkTrackingSystems.Csv, WorkTrackingSystems.ServiceNow];

        [TestCase(null, false, false)]
        [TestCase("false", false, false)]
        [TestCase("true", false, true)]
        [TestCase(null, true, true)]
        public void ATrackerThatIsNotFinished_IsOfferedWhereTheSettingOrADevelopmentRunSaysSo(string? setting, bool isDevelopment, bool offered)
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Preview:KanbanAsCode"] = setting }).Build();

            var trackers = new OfferedTrackers(configuration, Mock.Of<IPlatformService>(platform => platform.IsDevEnvironment == isDevelopment));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(trackers.All, Is.EqualTo(offered ? [.. FinishedTrackers, WorkTrackingSystems.KanbanAsCode] : FinishedTrackers));
            Assert.That(trackers.RefusalOf(WorkTrackingSystems.KanbanAsCode), Is.EqualTo(offered ? null : "Kanban as Code is not available on this server."));
            Assert.That(FinishedTrackers.Select(trackers.RefusalOf), Is.All.Null);
        }

        [Test]
        public void ANumberThatIsNoTracker_IsRefusedWithTheTrackersToChooseFrom()
        {
            var trackers = new OfferedTrackers(new ConfigurationBuilder().Build(), Mock.Of<IPlatformService>());

            Assert.That(trackers.RefusalOf((WorkTrackingSystems)99), Is.EqualTo("There is no tracker 99. Use one of these: AzureDevOps, Jira, Linear, Csv, ServiceNow."));
        }
    }
}
