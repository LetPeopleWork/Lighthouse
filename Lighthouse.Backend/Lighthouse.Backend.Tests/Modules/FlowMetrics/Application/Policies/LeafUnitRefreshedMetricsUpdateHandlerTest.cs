using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application.Policies
{
    [TestFixture]
    public class LeafUnitRefreshedMetricsUpdateHandlerTest
    {
        [Test]
        public void HandleAsync_TheSaveFails_ReportsItAndLeavesTheNewUpdateTimeToTheNextSaveOfTheScope()
        {
            var leafUnit = new Team { Id = 12, Name = "Leaf unit", UpdateTime = TestToday.FrozenNow.UtcDateTime.AddDays(-1) };
            var unitStore = new Mock<IUnitStore>();
            unitStore.Setup(store => store.SaveChanges()).ThrowsAsync(new InvalidOperationException("The database refused to save the unit."));
            var subject = new LeafUnitRefreshedMetricsUpdateHandler(
                Mock.Of<IUnitReader>(units => units.FindTeam(leafUnit.Id) == leafUnit),
                unitStore.Object,
                MetricsServiceBuilder.CachesOfTheirOwn(),
                TestToday.Clock,
                Mock.Of<ILogger<LeafUnitRefreshedMetricsUpdateHandler>>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => subject.HandleAsync(new TeamDataRefreshed(leafUnit.Id), CancellationToken.None), Throws.InvalidOperationException);
                Assert.That(leafUnit.UpdateTime, Is.EqualTo(TestToday.FrozenNow.UtcDateTime));
            }
        }
    }
}
