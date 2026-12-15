using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Services.Implementation.BackgroundServices.Update
{
    /// <summary>
    /// A cheaper refresh downloads only what moved, and the refresh record the operator reads afterwards has
    /// to say so: a record that always claims a full download hides every saving the cheaper refresh made.
    /// </summary>
    public class RefreshLogKeepsTheSyncModeTest : UpdateServiceTestBase
    {
        private RefreshLog? recordedRefresh;

        private Mock<IRefreshLogService> refreshLogServiceMock = null!;

        [SetUp]
        public void SetUp()
        {
            recordedRefresh = null;
            refreshLogServiceMock = new Mock<IRefreshLogService>();
            refreshLogServiceMock
                .Setup(x => x.LogRefreshAsync(It.IsAny<RefreshLog>()))
                .Callback((RefreshLog entry) => recordedRefresh = entry)
                .Returns(Task.CompletedTask);

            var cryptoServiceMock = new Mock<ICryptoService>();
            cryptoServiceMock
                .Setup(x => x.Read(It.IsAny<string>()))
                .Returns((string storedValue) => new SecretReadResult(SecretState.Envelope, storedValue, "current"));

            SetupServiceProviderMock(cryptoServiceMock.Object);
            SetupServiceProviderMock(refreshLogServiceMock.Object);
            SetupServiceProviderMock(new Mock<ILicenseService>().Object);
            SetupServiceProviderMock(new Mock<IWriteBackTriggerService>().Object);
        }

        [Test]
        public void ARefreshOfATeamThatDownloadedNothingNewStoresADeltaRecordWithItsCounts()
        {
            var team = new Team
            {
                Id = 1,
                Name = "Team",
                StoredOn = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.AzureDevOps },
                UpdateTime = Now.AddDays(-1),
            };
            var teamRepoMock = UnitRepositoryDoubles.Teams();
            teamRepoMock.Setup(x => x.GetAll()).Returns([team]);
            teamRepoMock.Setup(x => x.GetById(team.Id)).Returns(team);
            var teamDataServiceMock = new Mock<ITeamDataService>();
            teamDataServiceMock.Setup(x => x.UpdateTeamData(It.IsAny<TeamOnItsConnection>())).ReturnsAsync(SyncOutcome.DeltaSync(3, 0));
            var appSettingServiceMock = new Mock<IAppSettingService>();
            appSettingServiceMock.Setup(x => x.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 10, RefreshAfter = 10, StartDelay = 0 });
            SetupServiceProviderMock<IRepository<Team>>(teamRepoMock.Object);
            SetupServiceProviderMock<IUnitReader>(new UnitReader(teamRepoMock.Object, UnitRepositoryDoubles.Portfolios().Object, Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>()));
            SetupServiceProviderMock(TestDoubles.ConnectionsOfTheUnitsRead.Of(teamRepoMock));
            SetupServiceProviderMock(teamDataServiceMock.Object);
            SetupServiceProviderMock(Mock.Of<ITrackedWorkItemCount>());
            SetupServiceProviderMock(appSettingServiceMock.Object);

            new TeamUpdater(new Mock<ILogger<TeamUpdater>>().Object, ServiceScopeFactory, UpdateQueueService, Time).TriggerUpdate(team.Id);

            ThenTheStoredRecordSaysADeltaOfThreeScannedAndNoneFetched();
        }

        [Test]
        public void ARefreshOfAPortfolioThatDownloadedNothingNewStoresADeltaRecordWithItsCounts()
        {
            var portfolio = new Portfolio
            {
                Id = 2,
                Name = "Release 1",
                StoredOn = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Jira },
                UpdateTime = Now,
            };
            portfolio.WorkItemTypes.Add("Feature");
            var projectRepoMock = UnitRepositoryDoubles.Portfolios();
            projectRepoMock.Setup(x => x.GetAll()).Returns([portfolio]);
            projectRepoMock.Setup(x => x.GetById(portfolio.Id)).Returns(portfolio);
            var upperUnitRefreshMock = new Mock<IUpperUnitRefresh>();
            upperUnitRefreshMock.Setup(x => x.UpdateFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>())).ReturnsAsync(SyncOutcome.DeltaSync(3, 0));
            var teamRepoMock = UnitRepositoryDoubles.Teams();
            teamRepoMock.Setup(x => x.GetAll()).Returns([]);
            var dispatcherMock = new Mock<IDomainEventDispatcher>();
            dispatcherMock.Setup(x => x.PublishAsync(It.IsAny<PortfolioFeaturesRefreshed>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            dispatcherMock.Setup(x => x.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            var appSettingServiceMock = new Mock<IAppSettingService>();
            appSettingServiceMock.Setup(x => x.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 10, RefreshAfter = 10, StartDelay = 0 });
            SetupServiceProviderMock<IRepository<Portfolio>>(projectRepoMock.Object);
            SetupServiceProviderMock(upperUnitRefreshMock.Object);
            SetupServiceProviderMock<IRepository<Team>>(teamRepoMock.Object);
            SetupServiceProviderMock<IUnitReader>(new UnitReader(teamRepoMock.Object, projectRepoMock.Object, Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>()));
            SetupServiceProviderMock(TestDoubles.ConnectionsOfTheUnitsRead.Of(teamRepoMock, projectRepoMock));
            SetupServiceProviderMock(new Mock<ITeamDataService>().Object);
            SetupServiceProviderMock(appSettingServiceMock.Object);
            SetupServiceProviderMock(new Mock<IForecastService>().Object);
            SetupServiceProviderMock(new Mock<IDeliveryRepository>().Object);
            SetupServiceProviderMock(new Mock<IDeliveryRuleService>().Object);
            SetupServiceProviderMock(new Mock<IDeliverySourceSyncService>().Object);
            SetupServiceProviderMock<IFeatureListReader>(new Lighthouse.Backend.Tests.TestDoubles.FeaturesHeldByTheUpperUnits(_ => []));
            var portfolioRepositoryMock = new Mock<IPortfolioRepository>();
            portfolioRepositoryMock.Setup(x => x.FeatureCountOf(It.IsAny<int>())).Returns(0);
            SetupServiceProviderMock(portfolioRepositoryMock.Object);

            new PortfolioUpdater(
                new Mock<ILogger<PortfolioUpdater>>().Object, ServiceScopeFactory, UpdateQueueService,
                new Mock<IOrphanedFeatureCleanupService>().Object, dispatcherMock.Object, new Mock<IForecastUpdater>().Object, Time)
                .TriggerUpdate(portfolio.Id);

            ThenTheStoredRecordSaysADeltaOfThreeScannedAndNoneFetched();
        }

        private void ThenTheStoredRecordSaysADeltaOfThreeScannedAndNoneFetched()
        {
            Assert.That(recordedRefresh, Is.Not.Null, "The refresh stored no record at all, so the operator sees nothing of it.");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(recordedRefresh!.Mode, Is.EqualTo(SyncMode.Delta), "A cheaper refresh was stored as another mode, so the operator cannot see the saving.");
                Assert.That(recordedRefresh.RecordsScanned, Is.EqualTo(3), "The scanned count of the refresh was not stored.");
                Assert.That(recordedRefresh.RecordsFetched, Is.Zero, "The fetched count of a refresh that downloaded nothing new was not stored as zero.");
                Assert.That(recordedRefresh.Success, Is.True, "A cheaper refresh that worked was stored as failed.");
            }
        }
    }
}
