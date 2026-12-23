using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Units
{
    public class UnitSettingsServiceTest
    {
        private static readonly string[] OneRequestThenTriggersFromTheLeafUp = ["publish refresh requested for Team 12, Team 11, 3 31, Portfolio 21", "trigger 12", "trigger 11", "trigger 31", "trigger 21"];

        private Mock<IUnitReader> unitReaderMock;
        private Mock<IUnitStore> unitStoreMock;
        private Mock<IDomainEventDispatcher> domainEventDispatcherMock = null!;

        private Mock<IUnitRefresh> unitRefreshMock;
        private List<string> calls;
        private StructureRead structure;

        [SetUp]
        public void Setup()
        {
            calls = [];
            structure = new StructureRead.NotMigrated();
            unitReaderMock = new Mock<IUnitReader>();
            unitStoreMock = new Mock<IUnitStore>();
            unitStoreMock.Setup(x => x.Update(It.IsAny<Team>())).Callback<Team>(team => calls.Add($"update Team {team.Id} named {team.Name}"));
            unitStoreMock.Setup(x => x.Update(It.IsAny<Portfolio>())).Callback<Portfolio>(portfolio => calls.Add($"update Portfolio {portfolio.Id} named {portfolio.Name}"));
            unitStoreMock.Setup(x => x.SaveChanges()).Callback(() => calls.Add("save")).Returns(Task.CompletedTask);
            domainEventDispatcherMock = new Mock<IDomainEventDispatcher>();
            domainEventDispatcherMock
                .Setup(x => x.PublishAsync(It.IsAny<UnitRefreshRequested>(), It.IsAny<CancellationToken>()))
                .Callback<UnitRefreshRequested, CancellationToken>((requested, _) => calls.Add($"publish refresh requested for {string.Join(", ", requested.Units.Select(unit => $"{unit.Level} {unit.Number}"))}"))
                .Returns(Task.CompletedTask);
            unitRefreshMock = new Mock<IUnitRefresh>();
            unitRefreshMock.Setup(x => x.TriggerUpdate(It.IsAny<UnitId>())).Callback<UnitId>(unit => calls.Add($"trigger {unit.Number}"));
        }

        [Test]
        public async Task SaveTeam_StoredTeam_AppliesTheRequestedSettingsThenUpdatesAndSavesIt()
        {
            unitReaderMock.Setup(x => x.FindTeam(132)).Returns(new Team { Id = 132, Name = "Old" });

            var outcome = await CreateSubject().SaveTeam(132, team => team.Name = "Updated Team", CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.UnitSaved(UnitId.ForTeam(132))));
                Assert.That(calls, Is.EqualTo(new List<string> { "update Team 132 named Updated Team", "save" }));
            }
        }

        [Test]
        public async Task SaveTeam_TeamNotStored_IsNotFoundAndNothingIsApplied()
        {
            var applied = false;

            var outcome = await CreateSubject().SaveTeam(1, _ => applied = true, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.UnitToSaveNotFound(UnitId.ForTeam(1))));
                Assert.That(applied, Is.False);
                Assert.That(calls, Is.Empty);
            }
        }

        [Test]
        public async Task SavePortfolio_StoredPortfolio_AppliesTheRequestedSettingsThenUpdatesAndSavesIt()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(132)).Returns(new Portfolio { Id = 132, Name = "Old" });

            var outcome = await CreateSubject().SavePortfolio(132, portfolio => portfolio.Name = "Updated Portfolio", CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.UnitSaved(UnitId.ForPortfolio(132))));
                Assert.That(calls, Is.EqualTo(new List<string> { "update Portfolio 132 named Updated Portfolio", "save" }));
            }
        }

        [Test]
        public async Task SavePortfolio_PortfolioNotStored_IsNotFoundAndNothingIsApplied()
        {
            var applied = false;

            var outcome = await CreateSubject().SavePortfolio(1, _ => applied = true, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.UnitToSaveNotFound(UnitId.ForPortfolio(1))));
                Assert.That(applied, Is.False);
                Assert.That(calls, Is.Empty);
            }
        }

        [Test]
        public async Task RequestRefresh_StoredTeam_PublishesTheRequestThenTriggersTeamUpdate()
        {
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(new Team { Id = 12 });

            var refresh = await CreateSubject().RequestRefresh(UnitId.ForTeam(12), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refresh, Is.EqualTo(new RefreshRequest.RefreshQueued(UnitId.ForTeam(12))));
                Assert.That(calls, Is.EqualTo(new List<string> { "publish refresh requested for Team 12", "trigger 12" }));
            }
        }

        [Test]
        public async Task RequestRefresh_TeamNotStored_IsNotFoundAndNothingIsPublishedOrTriggered()
        {
            var refresh = await CreateSubject().RequestRefresh(UnitId.ForTeam(12), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refresh, Is.EqualTo(new RefreshRequest.UnitToRefreshNotFound(UnitId.ForTeam(12))));
                Assert.That(calls, Is.Empty);
            }
        }

        [Test]
        public async Task RequestRefresh_Portfolio_PublishesTheRequestThenTriggersPortfolioUpdate()
        {
            var refresh = await CreateSubject().RequestRefresh(UnitId.ForPortfolio(42), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refresh, Is.EqualTo(new RefreshRequest.RefreshQueued(UnitId.ForPortfolio(42))));
                Assert.That(calls, Is.EqualTo(new List<string> { "publish refresh requested for Portfolio 42", "trigger 42" }));
            }
        }

        [Test]
        public async Task RequestRefreshOfEveryUnit_PublishesOneRequestForAllThenTriggersLevelByLevelFromTheLeafUp()
        {
            // Level 3 was added between the Teams and level 2, so the order of the numbers is not the order of the places.
            structure = new StructureRead.Migrated(new OrganisationStructureView(
            [
                new LevelView(LevelId.Portfolio, 3, "Portfolio", "Portfolios", "Feature", "Features"),
                new LevelView(LevelId.Team, 1, "Team", "Teams", "Task", "Tasks"),
                new LevelView(LevelId.FromNumber(3), 2, "Program", "Programs", "Epic", "Epics"),
            ]));
            unitReaderMock.Setup(x => x.AllUnits()).Returns([new Portfolio { Id = 21 }, UpperUnitOn(3, 31), new Team { Id = 12 }, new Team { Id = 11 }]);

            await CreateSubject().RequestRefreshOfEveryUnit(CancellationToken.None);

            Assert.That(calls, Is.EqualTo(OneRequestThenTriggersFromTheLeafUp));
        }

        [Test]
        public void RequestRefreshOfEveryUnit_CancelledWhileTheRequestIsPublished_TriggersNothing()
        {
            using var cancellation = new CancellationTokenSource();
            unitReaderMock.Setup(x => x.AllUnits()).Returns([new Team { Id = 12 }]);
            domainEventDispatcherMock
                .Setup(x => x.PublishAsync(It.IsAny<UnitRefreshRequested>(), It.IsAny<CancellationToken>()))
                .Callback(cancellation.Cancel)
                .Returns(Task.CompletedTask);

            Assert.That(async () => await CreateSubject().RequestRefreshOfEveryUnit(cancellation.Token), Throws.InstanceOf<OperationCanceledException>());

            Assert.That(calls, Is.Empty);
        }

        private static Portfolio UpperUnitOn(int level, int id)
        {
            var unit = new Portfolio { Id = id };
            unit.PlaceOnUpperLevel(LevelId.FromNumber(level));
            return unit;
        }

        [Test]
        public async Task RequestRefresh_UnitOnNoKnownLevel_IsNotFoundAndNothingIsPublishedOrTriggered()
        {
            var unit = new UnitId(new LevelId(0), 3);

            var refresh = await CreateSubject().RequestRefresh(unit, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refresh, Is.EqualTo(new RefreshRequest.UnitToRefreshNotFound(unit)));
                Assert.That(calls, Is.Empty);
            }
        }

        [Test]
        public async Task RequestRefresh_TeamThatNeedsItemTypes_IsRefusedAndNothingIsPublishedOrTriggered()
        {
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(new Team { Id = 12, NeedsItemTypes = true });

            var refresh = await CreateSubject().RequestRefresh(UnitId.ForTeam(12), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refresh, Is.EqualTo(new RefreshRequest.UnitNeedsItemTypes(UnitId.ForTeam(12))));
                Assert.That(calls, Is.Empty);
            }
        }

        [Test]
        public async Task RequestRefresh_PortfolioThatNeedsItemTypes_IsRefusedAndNothingIsPublishedOrTriggered()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(42)).Returns(new Portfolio { Id = 42, NeedsItemTypes = true });

            var refresh = await CreateSubject().RequestRefresh(UnitId.ForPortfolio(42), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refresh, Is.EqualTo(new RefreshRequest.UnitNeedsItemTypes(UnitId.ForPortfolio(42))));
                Assert.That(calls, Is.Empty);
            }
        }

        [Test]
        public async Task ReadTeamSettings_StoredTeam_IsFoundWithTheStoredTeamAndNothingIsSaved()
        {
            var stored = new Team { Id = 12, Name = "El Teamo" };
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(stored);

            var view = await CreateSubject().ReadTeamSettings(12, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(view, Is.InstanceOf<TeamSettingsView.Found>());
                Assert.That(((TeamSettingsView.Found)view).Team, Is.SameAs(stored));
                Assert.That(calls, Is.Empty);
            }
        }

        [Test]
        public async Task ReadTeamSettings_TeamNotStored_IsNotFound()
        {
            var view = await CreateSubject().ReadTeamSettings(1, CancellationToken.None);

            Assert.That(view, Is.EqualTo(new TeamSettingsView.TeamNotFound(1)));
        }

        private UnitSettingsService CreateSubject()
        {
            var structureQuery = new Mock<IOrganisationStructureQuery>();
            structureQuery.Setup(x => x.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(structure);

            return new(unitReaderMock.Object, unitStoreMock.Object, unitRefreshMock.Object, Mock.Of<IUnitItemTypes>(), domainEventDispatcherMock.Object, AMappingStoreThatCommitsTheWork(), structureQuery.Object);
        }

        // The save runs its work in the mapping store's transaction; here every transaction commits what it runs.
        private static IConnectionMappingStore AMappingStoreThatCommitsTheWork()
        {
            var store = new Mock<IConnectionMappingStore>();
            store.Setup(each => each.InOneTransaction(It.IsAny<Func<CancellationToken, Task<bool>>>(), It.IsAny<CancellationToken>()))
                .Returns((Func<CancellationToken, Task<bool>> work, CancellationToken cancellationToken) => work(cancellationToken));
            return store.Object;
        }
    }
}
