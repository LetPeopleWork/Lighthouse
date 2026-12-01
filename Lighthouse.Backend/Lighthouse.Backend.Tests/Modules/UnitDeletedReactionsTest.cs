using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Lighthouse.Backend.Modules.Forecasting.Application.Policies;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Update;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules
{
    /// <summary>Every module's reaction to a deleted unit refuses a missing event before it touches anything.</summary>
    [TestFixture]
    public class UnitDeletedReactionsTest
    {
        private static IEnumerable<TestCaseData> Reactions()
        {
            yield return new TestCaseData(new UnitDeletedMembershipCleanupHandler(Mock.Of<IRbacAdministrationService>(MockBehavior.Strict), Mock.Of<ILogger<UnitDeletedMembershipCleanupHandler>>()))
                .SetName("Access forgets the deleted unit's members");
            yield return new TestCaseData(new UnitDeletedSnapshotCleanupHandler(
                    Mock.Of<IBlockedCountSnapshotRepository>(MockBehavior.Strict), Mock.Of<IPercentilesOverTimeSnapshotRepository>(MockBehavior.Strict),
                    Mock.Of<IProcessBehaviorSnapshotRepository>(MockBehavior.Strict), Mock.Of<IWithinSleSnapshotRepository>(MockBehavior.Strict)))
                .SetName("Flow metrics forget the deleted unit's snapshots");
            yield return new TestCaseData(new TeamDeletedForecastRetriggerHandler(Mock.Of<IUnitRefresh>(MockBehavior.Strict)))
                .SetName("Forecasting refreshes the Portfolios that referenced it");
            yield return new TestCaseData(new PortfolioDeletedOrphanedFeatureCleanupHandler(Mock.Of<IOrphanedFeatureCleanupService>(MockBehavior.Strict)))
                .SetName("Work items clean up the Features it left in no Portfolio");
            yield return new TestCaseData(new TeamDeletedRefreshLogCleanupHandler(Mock.Of<IRefreshLogService>(MockBehavior.Strict)))
                .SetName("Work items forget its refresh logs");
        }

        [TestCaseSource(nameof(Reactions))]
        public async Task A_missing_event_is_refused(IDomainEventHandler<UnitDeleted> reaction)
        {
            await Assert.ThatAsync(() => reaction.HandleAsync(null!, CancellationToken.None), Throws.ArgumentNullException);
        }
    }
}
