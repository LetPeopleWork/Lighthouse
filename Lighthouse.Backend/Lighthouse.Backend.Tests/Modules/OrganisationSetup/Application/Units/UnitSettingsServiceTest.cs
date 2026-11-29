using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Units
{
    public class UnitSettingsServiceTest
    {
        private Mock<IRepository<Team>> teamRepositoryMock;
        private Mock<IPortfolioRepository> portfolioRepositoryMock;
        private Mock<IForecastInputFingerprintStore> fingerprintStoreMock = null!;

        private Mock<ITeamUpdater> teamUpdaterMock;
        private Mock<IPortfolioUpdater> portfolioUpdaterMock;
        private List<string> calls;

        [SetUp]
        public void Setup()
        {
            calls = [];
            teamRepositoryMock = new Mock<IRepository<Team>>();
            teamRepositoryMock.Setup(x => x.Update(It.IsAny<Team>())).Callback<Team>(team => calls.Add($"update Team {team.Id} named {team.Name}"));
            teamRepositoryMock.Setup(x => x.Save()).Callback(() => calls.Add("save")).Returns(Task.CompletedTask);
            portfolioRepositoryMock = new Mock<IPortfolioRepository>();
            fingerprintStoreMock = new Mock<IForecastInputFingerprintStore>();
            portfolioRepositoryMock.Setup(x => x.GetPortfolioIdsForTeam(It.IsAny<int>())).Returns([]);
            portfolioRepositoryMock.Setup(x => x.Update(It.IsAny<Portfolio>())).Callback<Portfolio>(portfolio => calls.Add($"update Portfolio {portfolio.Id} named {portfolio.Name}"));
            portfolioRepositoryMock.Setup(x => x.Save()).Callback(() => calls.Add("save")).Returns(Task.CompletedTask);
            fingerprintStoreMock
                .Setup(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyCollection<UnitId>, CancellationToken>((units, _) => calls.Add($"forget {string.Join(",", units.Select(unit => unit.Number).Order())}"))
                .Returns(Task.CompletedTask);
            teamUpdaterMock = new Mock<ITeamUpdater>();
            teamUpdaterMock.Setup(x => x.TriggerUpdate(It.IsAny<int>())).Callback<int>(id => calls.Add($"trigger {id}"));
            portfolioUpdaterMock = new Mock<IPortfolioUpdater>();
            portfolioUpdaterMock.Setup(x => x.TriggerUpdate(It.IsAny<int>())).Callback<int>(id => calls.Add($"trigger {id}"));
        }

        [Test]
        public async Task SaveTeam_StoredTeam_AppliesTheRequestedSettingsThenUpdatesAndSavesIt()
        {
            teamRepositoryMock.Setup(x => x.GetById(132)).Returns(new Team { Id = 132, Name = "Old" });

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
            portfolioRepositoryMock.Setup(x => x.GetById(132)).Returns(new Portfolio { Id = 132, Name = "Old" });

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
        public async Task RequestRefresh_StoredTeam_ForgetsWhatWasConfirmedForItsPortfoliosThenTriggersTeamUpdate()
        {
            teamRepositoryMock.Setup(x => x.GetById(12)).Returns(new Team { Id = 12 });
            portfolioRepositoryMock.Setup(x => x.GetPortfolioIdsForTeam(12)).Returns([7, 8]);

            var refresh = await CreateSubject().RequestRefresh(UnitId.ForTeam(12), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refresh, Is.EqualTo(new RefreshRequest.RefreshQueued(UnitId.ForTeam(12))));
                Assert.That(calls, Is.EqualTo(new List<string> { "forget 7,8", "trigger 12" }));
            }
        }

        [Test]
        public async Task RequestRefresh_TeamNotStored_IsNotFoundAndNothingIsForgottenOrTriggered()
        {
            var refresh = await CreateSubject().RequestRefresh(UnitId.ForTeam(12), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refresh, Is.EqualTo(new RefreshRequest.UnitToRefreshNotFound(UnitId.ForTeam(12))));
                Assert.That(calls, Is.Empty);
            }
        }

        [Test]
        public async Task RequestRefresh_Portfolio_ForgetsWhatWasConfirmedThenTriggersPortfolioUpdate()
        {
            var refresh = await CreateSubject().RequestRefresh(UnitId.ForPortfolio(42), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refresh, Is.EqualTo(new RefreshRequest.RefreshQueued(UnitId.ForPortfolio(42))));
                Assert.That(calls, Is.EqualTo(new List<string> { "forget 42", "trigger 42" }));
            }
        }

        [Test]
        public async Task RequestRefresh_UnitOnNoKnownLevel_IsNotFoundAndNothingIsForgottenOrTriggered()
        {
            var unit = new UnitId("Squad", 3);

            var refresh = await CreateSubject().RequestRefresh(unit, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refresh, Is.EqualTo(new RefreshRequest.UnitToRefreshNotFound(unit)));
                Assert.That(calls, Is.Empty);
            }
        }

        [Test]
        public async Task ReadTeamSettings_StoredTeam_IsFoundWithTheStoredTeamAndNothingIsSaved()
        {
            var stored = new Team { Id = 12, Name = "El Teamo" };
            teamRepositoryMock.Setup(x => x.GetById(12)).Returns(stored);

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
            => new(teamRepositoryMock.Object, portfolioRepositoryMock.Object, teamUpdaterMock.Object, portfolioUpdaterMock.Object, Mock.Of<IUnitItemTypes>(), fingerprintStoreMock.Object);
    }
}
