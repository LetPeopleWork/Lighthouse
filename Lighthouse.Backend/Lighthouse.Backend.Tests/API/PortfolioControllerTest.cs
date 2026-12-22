using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Tests.API
{
    public class PortfolioControllerTest
    {
        private readonly List<Feature> arrangedFeatures = [];

        // Each arranged Feature gets an id of its own, as a stored one has, so the walk below items reads each once.
        private void Hold(Portfolio portfolio, Feature feature)
        {
            if (feature.Id == 0)
            {
                feature.Id = arrangedFeatures.Count + 1000;
            }

            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        private List<Feature> FeaturesHeldBy(Portfolio portfolio) => FeaturesHeldBy(portfolio.Id);

        private List<Feature> FeaturesHeldBy(int portfolioId) => [.. arrangedFeatures.Where(feature => feature.UpperUnits.Exists(owner => owner.Id == portfolioId))];

        private Mock<IPortfolioRepository> portfolioRepoMock;
        private Mock<IUnitReader> unitReaderMock;
        private Mock<IUnitStore> unitStoreMock;
        private Mock<IRbacAdministrationService> rbacAdministrationServiceMock;

        private Mock<IUnitSettings> unitSettingsMock;
        private Mock<IUnitLifecycle> unitLifecycleMock;
        private Mock<IBlockedItemService> blockedItemServiceMock;
        private Mock<IConnectionReader> connectionReaderMock;
        private Mock<ITerminologyService> terminologyServiceMock;
        private IDefaultSizeGuessStore defaultSizeGuessStore = null!;
        private Mock<IUpperUnitStartsOver> upperUnitStartsOverMock;

        [SetUp]
        public void Setup()
        {
            arrangedFeatures.Clear();

            portfolioRepoMock = new Mock<IPortfolioRepository>();
            upperUnitStartsOverMock = new Mock<IUpperUnitStartsOver>();
            connectionReaderMock = new Mock<IConnectionReader>();
            connectionReaderMock.Setup(x => x.Find(It.IsAny<int>())).Returns((int id) => TestDoubles.ConnectionsOfTheUnitsRead.Of(unitReaderMock, portfolioRepoMock).Find(id) ?? new WorkTrackingSystemConnection { Id = id });
            terminologyServiceMock = new Mock<ITerminologyService>();
            unitReaderMock = new Mock<IUnitReader>();
            unitReaderMock.Setup(x => x.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns(UnitNames.None);
            unitStoreMock = new Mock<IUnitStore>();
            rbacAdministrationServiceMock = new Mock<IRbacAdministrationService>();
            unitSettingsMock = new Mock<IUnitSettings>();
            unitSettingsMock
                .Setup(x => x.SavePortfolio(It.IsAny<int>(), It.IsAny<Action<Portfolio>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((int portfolioId, Action<Portfolio> applyRequestedSettings, CancellationToken _) => SavedWith(portfolioId, applyRequestedSettings));
            unitSettingsMock
                .Setup(x => x.RequestRefresh(It.IsAny<UnitId>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((UnitId unit, CancellationToken _) => new RefreshRequest.RefreshQueued(unit));
            unitLifecycleMock = new Mock<IUnitLifecycle>();
            unitLifecycleMock
                .Setup(x => x.Delete(It.IsAny<UnitId>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((UnitId unit, CancellationToken _) => new DeletionOutcome.Deleted(unit, []));
            blockedItemServiceMock = new Mock<IBlockedItemService>();
            blockedItemServiceMock
                .Setup(x => x.GetEffectiveRuleSet(It.IsAny<Unit>()))
                .Returns(new WorkItemRuleSet());
            blockedItemServiceMock
                .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<Unit>(), It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(true);
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().ToArray());
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().ToArray());
            defaultSizeGuessStore = new Lighthouse.Backend.Tests.TestDoubles.SizeGuessFromTheColumns(id => unitReaderMock.Object.FindUpperUnit(id) ?? portfolioRepoMock.Object.OneWithoutForecasts(id));
        }

        [Test]
        public async Task GetPortfolio_ReturnsSpecificPortfolio()
        {
            var testPortfolios = GetTestPortfolios();
            var testPortfolio = testPortfolios[^1];
            portfolioRepoMock.Setup(x => x.OneWithoutForecasts(42)).Returns(testPortfolio);

            var subject = CreateSubject();

            var result = await subject.Get(42);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var portfolioDto = okResult.Value as PortfolioDto;

                Assert.That(portfolioDto.Id, Is.EqualTo(testPortfolio.Id));
                Assert.That(portfolioDto.Name, Is.EqualTo(testPortfolio.Name));
            }
        }

        [Test]
        public async Task GetPortfolio_WhenSomeLinkedTeamsAreUnreadable_FiltersInvolvedTeams()
        {
            var visibleTeam = new Team { Id = 1, Name = "Visible Team" };
            var hiddenTeam = new Team { Id = 2, Name = "Hidden Team" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio" };
            Hold(portfolio, new Feature(visibleTeam, 3));
            Hold(portfolio, new Feature(hiddenTeam, 5));

            unitReaderMock.Setup(x => x.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns((IReadOnlyCollection<int> ids) => NamesOfTheTeams.Of(new[] { visibleTeam, hiddenTeam }.Where(team => ids.Contains(team.Id))));
            portfolioRepoMock.Setup(x => x.OneWithoutForecasts(42)).Returns(portfolio);
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([visibleTeam.Id]);

            var subject = CreateSubject();

            var result = await subject.Get(42);

            using (Assert.EnterMultipleScope())
            {
                var okResult = result.Result as OkObjectResult;
                var portfolioDto = okResult!.Value as PortfolioDto;

                Assert.That(portfolioDto!.InvolvedTeams.Select(t => t.Id), Is.EqualTo(new[] { visibleTeam.Id }));
            }
        }

        [Test]
        public async Task GetPortfolio_PortfolioNotFound_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var result = await subject.Get(1337);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());
                var notFoundResult = result.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public async Task UpdateFeaturesForPortfolio_AsksForThePortfoliosRefreshAndAnswersOk()
        {
            var subject = CreateSubject();

            var result = await subject.UpdateFeaturesForPortfolio(42, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<OkResult>());
                unitSettingsMock.Verify(x => x.RequestRefresh(UnitId.ForPortfolio(42), It.IsAny<CancellationToken>()), Times.Once);
            }
        }

        [Test]
        public async Task GetPortfolioSettings_PortfolioExists_ReturnsSettings()
        {
            var portfolio = new Portfolio
            {
                Id = 12,
                Name = "El Projecto",
                WorkItemTypes = ["Bug", "Feature"],
                DataRetrievalValue = "SELECT * FROM WorkItems",
                DefaultAmountOfWorkItemsPerFeature = 5,
                StoredOn = new WorkTrackingSystemConnection { Id = 101 },
            };

            portfolioRepoMock.Setup(x => x.OneWithoutForecasts(12)).Returns(portfolio);

            var subject = CreateSubject();

            var result = await subject.GetPortfolioSettings(12);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okObjectResult = result.Result as OkObjectResult;
                Assert.That(okObjectResult.StatusCode, Is.EqualTo(200));

                Assert.That(okObjectResult.Value, Is.InstanceOf<PortfolioSettingDto>());
                var portfolioSettingDto = okObjectResult.Value as PortfolioSettingDto;

                Assert.That(portfolioSettingDto.Id, Is.EqualTo(portfolio.Id));
                Assert.That(portfolioSettingDto.Name, Is.EqualTo(portfolio.Name));
                Assert.That(portfolioSettingDto.WorkItemTypes, Is.EqualTo(portfolio.WorkItemTypes));
                Assert.That(portfolioSettingDto.DataRetrievalValue, Is.EqualTo(portfolio.DataRetrievalValue));
                Assert.That(portfolioSettingDto.DefaultAmountOfWorkItemsPerFeature, Is.EqualTo(portfolio.DefaultAmountOfWorkItemsPerFeature));
                Assert.That(portfolioSettingDto.WorkTrackingSystemConnectionId, Is.EqualTo(portfolio.WorkTrackingSystemConnectionId));
            }
        }

        [Test]
        public async Task GetPortfolioSettings_WhenSomeLinkedTeamsAreUnreadable_FiltersInvolvedTeamsAndOwningTeam()
        {
            var visibleTeam = new Team { Id = 1, Name = "Visible Team" };
            var hiddenTeam = new Team { Id = 2, Name = "Hidden Team" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio", OwningTeam = hiddenTeam, OwningTeamId = hiddenTeam.Id, StoredOn = new WorkTrackingSystemConnection() };
            Hold(portfolio, new Feature(visibleTeam, 3));
            Hold(portfolio, new Feature(hiddenTeam, 5));

            unitReaderMock.Setup(x => x.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns((IReadOnlyCollection<int> ids) => NamesOfTheTeams.Of(new[] { visibleTeam, hiddenTeam }.Where(team => ids.Contains(team.Id))));
            portfolioRepoMock.Setup(x => x.OneWithoutForecasts(42)).Returns(portfolio);
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([visibleTeam.Id]);

            var subject = CreateSubject();
            var result = await subject.GetPortfolioSettings(42);

            using (Assert.EnterMultipleScope())
            {
                var okResult = result.Result as OkObjectResult;
                var dto = okResult!.Value as PortfolioSettingDto;

                Assert.That(dto!.InvolvedTeams.Select(t => t.Id), Is.EqualTo(new[] { visibleTeam.Id }));
                Assert.That(dto.OwningTeam, Is.Null);
            }
        }

        [Test]
        public async Task UpdatePortfolio_OwningTeamTheCallerCannotRead_KeepsTheOwner()
        {
            var owner = new Team { Id = 2, Name = "Hidden Owner" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio", OwningTeam = owner, OwningTeamId = owner.Id, StoredOn = new WorkTrackingSystemConnection() };
            ArrangeStoredPortfolio(portfolio, owner, readableTeamIds: []);
            var subject = CreateSubject();

            var read = await subject.GetPortfolioSettings(42);
            var readSettings = (PortfolioSettingDto)((OkObjectResult)read.Result!).Value!;
            var ownerShownToTheCaller = readSettings.OwningTeam;
            await subject.UpdatePortfolio(42, readSettings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerShownToTheCaller, Is.Null);
                Assert.That(portfolio.OwningTeam, Is.SameAs(owner));
            }
        }

        [Test]
        public async Task UpdatePortfolio_StoredOwnerNotLoadedAndUnreadable_KeepsTheOwner()
        {
            var owner = new Team { Id = 2, Name = "Hidden Owner" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio", OwningTeamId = owner.Id, StoredOn = new WorkTrackingSystemConnection() };
            ArrangeStoredPortfolio(portfolio, owner, readableTeamIds: []);
            var subject = CreateSubject();

            var settings = new PortfolioSettingDto(portfolio.OnItsConnection(), UnitSettingsForms.SizeGuessOf(portfolio), Feature.LeafUnitIdsOf(FeaturesHeldBy(portfolio)), OpenToTheReader.Nothing) { OwningTeam = null };
            await subject.UpdatePortfolio(42, settings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(portfolio.OwningTeamId, Is.EqualTo(owner.Id));
                Assert.That(portfolio.OwningTeam, Is.SameAs(owner));
            }
        }

        [TestCase(8, 1)]
        [TestCase(7, 0)]
        public async Task UpdatePortfolio_TheUpperUnitStartsOverOnlyWhenItMovesToAnotherConnection(int sentConnectionId, int timesStartedOver)
        {
            var owner = new Team { Id = 2, Name = "Owner" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio", OwningTeamId = owner.Id, StoredOn = new WorkTrackingSystemConnection { Id = 7 }, WorkTrackingSystemConnectionId = 7 };
            ArrangeStoredPortfolio(portfolio, owner, readableTeamIds: [owner.Id]);
            var subject = CreateSubject();

            var settings = new PortfolioSettingDto(portfolio.OnItsConnection(), UnitSettingsForms.SizeGuessOf(portfolio), Feature.LeafUnitIdsOf(FeaturesHeldBy(portfolio)), OpenToTheReader.Nothing) { WorkTrackingSystemConnectionId = sentConnectionId };
            await subject.UpdatePortfolio(42, settings);

            upperUnitStartsOverMock.Verify(x => x.LetGoOfEveryItem(portfolio), Times.Exactly(timesStartedOver));
        }

        [Test]
        public async Task UpdatePortfolio_StoredOwnerNotLoadedAndReadable_SavingNoOwnerClearsIt()
        {
            var owner = new Team { Id = 2, Name = "Owner" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio", OwningTeamId = owner.Id, StoredOn = new WorkTrackingSystemConnection() };
            ArrangeStoredPortfolio(portfolio, owner, readableTeamIds: [owner.Id]);
            var subject = CreateSubject();

            var settings = new PortfolioSettingDto(portfolio.OnItsConnection(), UnitSettingsForms.SizeGuessOf(portfolio), Feature.LeafUnitIdsOf(FeaturesHeldBy(portfolio)), OpenToTheReader.Nothing) { OwningTeam = null };
            await subject.UpdatePortfolio(42, settings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(portfolio.OwningTeamId, Is.Null);
                Assert.That(portfolio.OwningTeam, Is.Null);
            }
        }

        [Test]
        public async Task UpdatePortfolio_OwningTeamTheCallerCanRead_SavingNoOwnerClearsIt()
        {
            var owner = new Team { Id = 2, Name = "Owner" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio", OwningTeam = owner, OwningTeamId = owner.Id, StoredOn = new WorkTrackingSystemConnection() };
            ArrangeStoredPortfolio(portfolio, owner, readableTeamIds: [owner.Id]);
            var subject = CreateSubject();

            var read = await subject.GetPortfolioSettings(42);
            var settings = (PortfolioSettingDto)((OkObjectResult)read.Result!).Value!;
            settings.OwningTeam = null;
            await subject.UpdatePortfolio(42, settings);

            Assert.That(portfolio.OwningTeam, Is.Null);
        }

        [Test]
        public async Task UpdatePortfolio_OwningTeamTheCallerCanRead_CanChangeIt()
        {
            var owner = new Team { Id = 2, Name = "Owner" };
            var newOwner = new Team { Id = 3, Name = "New Owner" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio", OwningTeam = owner, OwningTeamId = owner.Id, StoredOn = new WorkTrackingSystemConnection() };
            ArrangeStoredPortfolio(portfolio, owner, readableTeamIds: [owner.Id, newOwner.Id]);
            unitReaderMock.Setup(x => x.FindTeam(newOwner.Id)).Returns(newOwner);
            var subject = CreateSubject();

            var read = await subject.GetPortfolioSettings(42);
            var settings = (PortfolioSettingDto)((OkObjectResult)read.Result!).Value!;
            settings.OwningTeam = new EntityReferenceDto(newOwner.Id, newOwner.Name);
            await subject.UpdatePortfolio(42, settings);

            Assert.That(portfolio.OwningTeam, Is.SameAs(newOwner));
        }

        [Test]
        public async Task UpdatePortfolio_WithRbacOff_SavingNoOwnerClearsIt()
        {
            var owner = new Team { Id = 2, Name = "Owner" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio", OwningTeam = owner, OwningTeamId = owner.Id, StoredOn = new WorkTrackingSystemConnection() };
            ArrangeStoredPortfolio(portfolio, owner, readableTeamIds: [owner.Id]);
            var subject = CreateSubject();

            var read = await subject.GetPortfolioSettings(42);
            var settings = (PortfolioSettingDto)((OkObjectResult)read.Result!).Value!;
            settings.OwningTeam = null;
            await subject.UpdatePortfolio(42, settings);

            Assert.That(portfolio.OwningTeam, Is.Null);
        }

        [Test]
        public async Task UpdatePortfolio_StoredOwnerUnreadable_TheOwnerKeptCarriesTheOwnersName()
        {
            var owner = new Team { Id = 2, Name = "Hidden Owner" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio", OwningTeamId = owner.Id, StoredOn = new WorkTrackingSystemConnection() };
            ArrangeStoredPortfolio(portfolio, owner, readableTeamIds: []);

            var settings = new PortfolioSettingDto(portfolio.OnItsConnection(), UnitSettingsForms.SizeGuessOf(portfolio), Feature.LeafUnitIdsOf(FeaturesHeldBy(portfolio)), OpenToTheReader.Nothing) { OwningTeam = null };
            await CreateSubject().UpdatePortfolio(42, settings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(settings.OwningTeam!.Id, Is.EqualTo(owner.Id));
                Assert.That(settings.OwningTeam.Name, Is.EqualTo("Hidden Owner"));
            }
        }

        [Test]
        public async Task UpdatePortfolio_StoredOwnerUnreadableAndGone_TheOwnerKeptCarriesAnEmptyName()
        {
            var owner = new Team { Id = 2, Name = "Gone Owner" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio", OwningTeamId = owner.Id, StoredOn = new WorkTrackingSystemConnection() };
            ArrangeStoredPortfolio(portfolio, owner, readableTeamIds: []);
            unitReaderMock.Setup(x => x.FindTeam(owner.Id)).Returns((Team?)null);

            var settings = new PortfolioSettingDto(portfolio.OnItsConnection(), UnitSettingsForms.SizeGuessOf(portfolio), Feature.LeafUnitIdsOf(FeaturesHeldBy(portfolio)), OpenToTheReader.Nothing) { OwningTeam = null };
            await CreateSubject().UpdatePortfolio(42, settings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(settings.OwningTeam!.Id, Is.EqualTo(owner.Id));
                Assert.That(settings.OwningTeam.Name, Is.EqualTo(string.Empty));
            }
        }

        [Test]
        public async Task UpdatePortfolio_SettingsCarryAConcurrencyToken_AppliesItToTheStoredPortfolio()
        {
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio", StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(x => x.FindUpperUnit(42)).Returns(portfolio);
            var token = Guid.NewGuid();

            await CreateSubject().UpdatePortfolio(42, new PortfolioSettingDto { Id = 42, Name = "Portfolio", WorkTrackingSystemConnectionId = 1, ConcurrencyToken = token });

            unitStoreMock.Verify(x => x.ApplyConcurrencyTokenForEdit(portfolio, token), Times.Once);
        }

        private void ArrangeStoredPortfolio(Portfolio portfolio, Team owner, int[] readableTeamIds)
        {
            portfolioRepoMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            unitReaderMock.Setup(x => x.FindUpperUnit(portfolio.Id)).Returns(portfolio);
            unitReaderMock.Setup(x => x.FindTeam(owner.Id)).Returns(owner);
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(readableTeamIds);
        }

        [Test]
        public async Task GetPortfolioSettings_PortfolioNotFound_ReturnsNotFoundResult()
        {
            var subject = CreateSubject();

            var result = await subject.GetPortfolioSettings(1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = result.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public async Task UpdatePortfolio_GivenNewPortfolioSettings_UpdatesPortfolioAsync()
        {
            var existingPortfolio = new Portfolio { Id = 132, StoredOn = new WorkTrackingSystemConnection() };
            connectionReaderMock.Setup(x => x.Find(202)).Returns(new WorkTrackingSystemConnection { Id = 202, AdditionalFieldDefinitions = { new AdditionalFieldDefinition { Id = 1 }, new AdditionalFieldDefinition { Id = 2 } } });
            var existingTeam = new Team { Id = 42, Name = "My Team" };

            unitReaderMock.Setup(x => x.FindUpperUnit(132)).Returns(existingPortfolio);
            unitReaderMock.Setup(x => x.FindTeam(42)).Returns(existingTeam);
            unitReaderMock.Setup(x => x.NamesOf(It.Is<IReadOnlyCollection<int>>(ids => ids.Contains(42)))).Returns(NamesOfTheTeams.Of([existingTeam]));

            var updatedPortfolioSettings = new PortfolioSettingDto
            {
                Id = 132,
                Name = "Updated Project",
                WorkItemTypes = ["Feature", "Bug"],
                DataRetrievalValue = "SELECT * FROM UpdatedWorkItems",
                DefaultAmountOfWorkItemsPerFeature = 10,
                WorkTrackingSystemConnectionId = 202,
                SizeEstimateAdditionalFieldDefinitionId = 1,
                OwningTeam = new EntityReferenceDto(existingTeam.Id, existingTeam.Name),
                FeatureOwnerAdditionalFieldDefinitionId = 2,
                ServiceLevelExpectationProbability = 95,
                ServiceLevelExpectationRange = 5,
                SystemWIPLimit = 12,
                BlockedRuleSetJson = "{\"version\":1,\"mode\":\"or\",\"conditions\":[{\"fieldKey\":\"feature.state\",\"operator\":\"equals\",\"value\":\"On Hold\"},{\"fieldKey\":\"feature.tags\",\"operator\":\"contains\",\"value\":\"Waiting for Review\"},{\"fieldKey\":\"feature.tags\",\"operator\":\"contains\",\"value\":\"Customer Feedback\"}]}"
            };

            var subject = CreateSubject();

            var result = await subject.UpdatePortfolio(132, updatedPortfolioSettings);

            VerifyPortfolioSaved(Times.Once());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okObjectResult = result.Result as OkObjectResult;
                Assert.That(okObjectResult.StatusCode, Is.EqualTo(200));

                Assert.That(okObjectResult.Value, Is.InstanceOf<PortfolioSettingDto>());
                var portfolioSettingDto = okObjectResult.Value as PortfolioSettingDto;

                Assert.That(portfolioSettingDto.Id, Is.EqualTo(updatedPortfolioSettings.Id));
                Assert.That(portfolioSettingDto.Name, Is.EqualTo(updatedPortfolioSettings.Name));
                Assert.That(portfolioSettingDto.WorkItemTypes, Is.EqualTo(updatedPortfolioSettings.WorkItemTypes));

                Assert.That(portfolioSettingDto.DataRetrievalValue, Is.EqualTo(updatedPortfolioSettings.DataRetrievalValue));
                Assert.That(portfolioSettingDto.DefaultAmountOfWorkItemsPerFeature, Is.EqualTo(updatedPortfolioSettings.DefaultAmountOfWorkItemsPerFeature));
                Assert.That(portfolioSettingDto.WorkTrackingSystemConnectionId, Is.EqualTo(updatedPortfolioSettings.WorkTrackingSystemConnectionId));
                Assert.That(portfolioSettingDto.SizeEstimateAdditionalFieldDefinitionId, Is.EqualTo(updatedPortfolioSettings.SizeEstimateAdditionalFieldDefinitionId));

                Assert.That(portfolioSettingDto.OwningTeam.Id, Is.EqualTo(existingTeam.Id));
                Assert.That(portfolioSettingDto.OwningTeam.Name, Is.EqualTo(existingTeam.Name));
                Assert.That(portfolioSettingDto.FeatureOwnerAdditionalFieldDefinitionId, Is.EqualTo(updatedPortfolioSettings.FeatureOwnerAdditionalFieldDefinitionId));

                Assert.That(portfolioSettingDto.ServiceLevelExpectationProbability, Is.EqualTo(updatedPortfolioSettings.ServiceLevelExpectationProbability));
                Assert.That(portfolioSettingDto.ServiceLevelExpectationRange, Is.EqualTo(updatedPortfolioSettings.ServiceLevelExpectationRange));

                Assert.That(portfolioSettingDto.SystemWIPLimit, Is.EqualTo(updatedPortfolioSettings.SystemWIPLimit));

                Assert.That(portfolioSettingDto.BlockedRuleSetJson, Does.Contain("On Hold"));
                Assert.That(portfolioSettingDto.BlockedRuleSetJson, Does.Contain("Waiting for Review"));
                Assert.That(portfolioSettingDto.BlockedRuleSetJson, Does.Contain("Customer Feedback"));
            }
        }

        [Test]
        public async Task UpdatePortfolio_BaselineShorterThan14Days_ReturnsBadRequest()
        {
            var updatedPortfolioSettings = new PortfolioSettingDto
            {
                Id = 132,
                Name = "Updated Portfolio",
                ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-10),
                ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-1),
                WorkTrackingSystemConnectionId = 1
            };

            var subject = CreateSubject();
            var result = await subject.UpdatePortfolio(132, updatedPortfolioSettings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequest = result.Result as BadRequestObjectResult;
                Assert.That(badRequest.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public async Task UpdatePortfolio_BaselineEndInFuture_ReturnsBadRequest()
        {
            var updatedPortfolioSettings = new PortfolioSettingDto
            {
                Id = 132,
                Name = "Updated Portfolio",
                ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-30),
                ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(5),
                WorkTrackingSystemConnectionId = 1
            };

            var subject = CreateSubject();
            var result = await subject.UpdatePortfolio(132, updatedPortfolioSettings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequest = result.Result as BadRequestObjectResult;
                Assert.That(badRequest.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public async Task UpdatePortfolio_ValidBaseline_ReturnsOk()
        {
            var existingPortfolio = new Portfolio { Id = 132, StoredOn = new WorkTrackingSystemConnection() };
            var existingTeam = new Team { Id = 42, Name = "My Team" };

            unitReaderMock.Setup(x => x.FindUpperUnit(132)).Returns(existingPortfolio);
            unitReaderMock.Setup(x => x.FindTeam(42)).Returns(existingTeam);

            var updatedPortfolioSettings = new PortfolioSettingDto
            {
                Id = 132,
                Name = "Updated Portfolio",
                ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-30),
                ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-1),
                DoneItemsCutoffDays = 180,
                WorkTrackingSystemConnectionId = 1,
                OwningTeam = new EntityReferenceDto(existingTeam.Id, existingTeam.Name),
            };

            var subject = CreateSubject();
            var result = await subject.UpdatePortfolio(132, updatedPortfolioSettings);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public void GetPortfolio_HasPortfolioReadRbacGuardAttribute()
        {
            var method = typeof(PortfolioController).GetMethod(nameof(PortfolioController.Get));
            var attribute = method?
                .GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(attribute, Is.Not.Null);
                Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.PortfolioRead));
                Assert.That(attribute.ScopeIdRouteKey, Is.EqualTo("portfolioId"));
            }
        }

        [Test]
        public async Task UpdatePortfolio_PortfolioNotFound_ReturnsNotFoundResultAsync()
        {
            var subject = CreateSubject();

            var result = await subject.UpdatePortfolio(1, new PortfolioSettingDto());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = result.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public async Task UpdatePortfolio_OfAStoredPortfolio_StagesTheRequestedSizeGuessForThatPortfolio()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(132)).Returns(new Portfolio { Id = 132, StoredOn = new WorkTrackingSystemConnection() });
            var storeMock = new Mock<IDefaultSizeGuessStore>();
            storeMock.Setup(x => x.Stage(It.IsAny<UnitId>(), It.IsAny<DefaultSizeGuessValues>(), It.IsAny<GuessedSizeUpdate>(), It.IsAny<CancellationToken>())).ReturnsAsync((UnitId _, DefaultSizeGuessValues values, GuessedSizeUpdate _, CancellationToken _) => values);
            defaultSizeGuessStore = storeMock.Object;
            var request = new PortfolioSettingDto
            {
                Id = 132,
                Name = "Updated Portfolio",
                DefaultAmountOfWorkItemsPerFeature = 9,
                UsePercentileToCalculateDefaultAmountOfWorkItems = true,
                PercentileHistoryInDays = 40,
                DefaultWorkItemPercentile = 80,
                OverrideRealChildCountStates = ["Analysis"],
            };

            await CreateSubject().UpdatePortfolio(132, request);

            storeMock.Verify(x => x.Stage(
                UnitId.ForPortfolio(132),
                It.Is<DefaultSizeGuessValues>(guess => guess.DefaultAmountOfWorkItemsPerFeature == 9
                    && guess.UsePercentileToCalculateDefaultAmountOfWorkItems
                    && guess.PercentileHistoryInDays == 40
                    && guess.DefaultWorkItemPercentile == 80
                    && guess.OverrideRealChildCountStates.Count == 1 && guess.OverrideRealChildCountStates[0] == "Analysis"),
                It.IsAny<GuessedSizeUpdate>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task UpdatePortfolio_PortfolioNotFound_StagesNoSizeGuess()
        {
            var storeMock = new Mock<IDefaultSizeGuessStore>();
            defaultSizeGuessStore = storeMock.Object;

            await CreateSubject().UpdatePortfolio(1, new PortfolioSettingDto());

            storeMock.Verify(x => x.Stage(It.IsAny<UnitId>(), It.IsAny<DefaultSizeGuessValues>(), It.IsAny<GuessedSizeUpdate>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task UpdatePortfolio_BlockedRuleSetFailsValidation_ReturnsBadRequest()
        {
            var portfolio = new Portfolio { Id = 1 };
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(portfolio);
            blockedItemServiceMock
                .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<Unit>(), It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(false);

            var dto = new PortfolioSettingDto
            {
                WorkTrackingSystemConnectionId = 1,
                BlockedRuleSetJson = "{\"version\":1,\"mode\":\"or\",\"conditions\":[{\"fieldKey\":\"feature.tags\",\"operator\":\"contains\",\"value\":\"\"}]}",
            };

            var subject = CreateSubject();
            var result = await subject.UpdatePortfolio(1, dto);

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task UpdatePortfolio_InvalidStateMappings_ReturnsBadRequest()
        {
            var portfolio = new Portfolio { Id = 1 };
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(portfolio);

            var dto = new PortfolioSettingDto
            {
                WorkTrackingSystemConnectionId = 1,
                StateMappings =
                [
                    new StateMappingDto { Name = "Group A", States = ["Active"] },
                    new StateMappingDto { Name = "Group A", States = ["Resolved"] }
                ]
            };

            var subject = CreateSubject();
            var result = await RefusalFilterTestHelper.AnsweredThroughTheRefusalFilter(() => subject.UpdatePortfolio(1, dto));

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task UpdatePortfolio_NamingAParentOverrideSourceThisVersionDoesNotKnow_IsRefusedNamingTheSourcesItKnows()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, StoredOn = new WorkTrackingSystemConnection() });
            var dto = new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, ParentOverrideSource = (SettingSource)7 };

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            var problem = result.Result.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That((result.Result as ObjectResult)?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("portfolio-setting-source-unknown"));
                Assert.That(problem?.Title, Is.EqualTo("The Portfolio names a source this version of Lighthouse does not know."));
                Assert.That(problem?.Detail, Is.EqualTo("The source of the Parent sources must be one of: ConnectionDefault, Own. Nothing was saved."));
            }

            VerifyPortfolioSaved(Times.Never());
        }

        [Test]
        public async Task UpdatePortfolio_OwningAParentOverrideFieldItsConnectionDoesNotHave_IsRefused()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, WorkTrackingSystemConnectionId = 1, StoredOn = AConnectionHoldingCausedBy() });
            var dto = new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, ParentOverrideSource = SettingSource.Own, ParentOverrideAdditionalFieldDefinitionId = 9 };

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            var problem = result.Result.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That((result.Result as ObjectResult)?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("portfolio-field-not-on-connection"));
                Assert.That(problem?.Title, Is.EqualTo("The Portfolio names a field its connection does not have."));
                Assert.That(problem?.Detail, Is.EqualTo("One of the Parent sources is not an Additional Field of this Portfolio's connection. Nothing was saved."));
            }

            VerifyPortfolioSaved(Times.Never());
        }

        [Test]
        public async Task UpdatePortfolio_AFollowersCopyStillNamingAFieldTheConnectionDropped_IsNotRefused()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, WorkTrackingSystemConnectionId = 1, StoredOn = AConnectionHoldingCausedBy() });
            var dto = new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, ParentOverrideSource = SettingSource.ConnectionDefault, ParentOverrideAdditionalFieldDefinitionId = 9 };

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public async Task UpdatePortfolio_NamingAParentOverrideSourceThisVersionDoesNotKnow_IsRefusedInTheWordsThisInstanceUses()
        {
            GivenThisInstanceCalls("Squad", "Squads", "Program", "Programs");
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, StoredOn = new WorkTrackingSystemConnection() });
            var dto = new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, ParentOverrideSource = (SettingSource)7 };

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            var problem = result.Result.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Extensions["code"], Is.EqualTo("portfolio-setting-source-unknown"));
                Assert.That(problem?.Title, Is.EqualTo("The Program names a source this version of Lighthouse does not know."));
            }
        }

        [Test]
        public async Task UpdatePortfolio_OwningAParentOverrideFieldItsConnectionDoesNotHave_IsRefusedInTheWordsThisInstanceUses()
        {
            GivenThisInstanceCalls("Squad", "Squads", "Program", "Programs");
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, WorkTrackingSystemConnectionId = 1, StoredOn = AConnectionHoldingCausedBy() });
            var dto = new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, ParentOverrideSource = SettingSource.Own, ParentOverrideAdditionalFieldDefinitionId = 9 };

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            var problem = result.Result.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Title, Is.EqualTo("The Program names a field its connection does not have."));
                Assert.That(problem?.Detail, Is.EqualTo("One of the Parent sources is not an Additional Field of this Program's connection. Nothing was saved."));
            }
        }

        [Test]
        public async Task UpdatePortfolio_NamingADependencyFieldSourceThisVersionDoesNotKnow_IsRefusedInTheWordsThisInstanceUses()
        {
            GivenThisInstanceCalls("Squad", "Squads", "Program", "Programs");
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, StoredOn = new WorkTrackingSystemConnection() });
            var dto = new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, DependencyFieldSource = (SettingSource)7 };

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            var problem = result.Result.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That((result.Result as ObjectResult)?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("portfolio-setting-source-unknown"));
                Assert.That(problem?.Title, Is.EqualTo("The Program names a source this version of Lighthouse does not know."));
                Assert.That(problem?.Detail, Is.EqualTo("The Dependency Field source must be one of: ConnectionDefault, Own. Nothing was saved."));
            }

            VerifyPortfolioSaved(Times.Never());
        }

        [Test]
        public async Task UpdatePortfolio_OwningADependencyFieldItsConnectionDoesNotHave_IsRefusedInTheWordsThisInstanceUses()
        {
            GivenThisInstanceCalls("Squad", "Squads", "Program", "Programs");
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, WorkTrackingSystemConnectionId = 1, StoredOn = AConnectionHoldingCausedBy() });
            var dto = new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, DependencyFieldSource = SettingSource.Own, DependencyOverrideAdditionalFieldDefinitionId = 9 };

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            var problem = result.Result.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That((result.Result as ObjectResult)?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("portfolio-field-not-on-connection"));
                Assert.That(problem?.Title, Is.EqualTo("The Program names a field its connection does not have."));
                Assert.That(problem?.Detail, Is.EqualTo("The Dependency Field is not an Additional Field of this Program's connection. Nothing was saved."));
            }

            VerifyPortfolioSaved(Times.Never());
        }

        [Test]
        public async Task UpdatePortfolio_AFollowersCopyStillNamingADependencyFieldTheConnectionDropped_IsNotRefused()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, WorkTrackingSystemConnectionId = 1, StoredOn = AConnectionHoldingCausedBy() });
            var dto = new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, DependencyFieldSource = SettingSource.ConnectionDefault, DependencyOverrideAdditionalFieldDefinitionId = 9 };

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public async Task UpdatePortfolio_OwningASizeEstimateFieldItsConnectionDoesNotHave_IsRefusedInTheWordsThisInstanceUses()
        {
            GivenThisInstanceCalls("Squad", "Squads", "Program", "Programs");
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, WorkTrackingSystemConnectionId = 1, StoredOn = AConnectionHoldingCausedBy() });
            var dto = new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, SizeEstimateSource = SettingSource.Own, SizeEstimateAdditionalFieldDefinitionId = 9 };

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            var problem = result.Result.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Extensions["code"], Is.EqualTo("portfolio-field-not-on-connection"));
                Assert.That(problem?.Detail, Is.EqualTo("The Size Estimate Field is not an Additional Field of this Program's connection. Nothing was saved."));
            }

            VerifyPortfolioSaved(Times.Never());
        }

        [Test]
        public async Task UpdatePortfolio_NamingASizeEstimateFieldSourceThisVersionDoesNotKnow_IsRefused()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, StoredOn = new WorkTrackingSystemConnection() });
            var dto = new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, SizeEstimateSource = (SettingSource)7 };

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            Assert.That(result.Result.TheProblem()?.Detail, Is.EqualTo("The Size Estimate Field source must be one of: ConnectionDefault, Own. Nothing was saved."));
        }

        [Test]
        public async Task UpdatePortfolio_OwningAFeatureOwnerFieldItsConnectionDoesNotHave_IsRefusedInTheWordsThisInstanceUses()
        {
            GivenThisInstanceCalls("Squad", "Squads", "Program", "Programs", feature: "Epic");
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, WorkTrackingSystemConnectionId = 1, StoredOn = AConnectionHoldingCausedBy() });
            var dto = new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, FeatureOwnerSource = SettingSource.Own, FeatureOwnerAdditionalFieldDefinitionId = 9 };

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            var problem = result.Result.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Extensions["code"], Is.EqualTo("portfolio-field-not-on-connection"));
                Assert.That(problem?.Detail, Is.EqualTo("The Epic Owner Field is not an Additional Field of this Program's connection. Nothing was saved."));
            }

            VerifyPortfolioSaved(Times.Never());
        }

        [Test]
        public async Task UpdatePortfolio_NamingAFeatureOwnerFieldSourceThisVersionDoesNotKnow_IsRefused()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, StoredOn = new WorkTrackingSystemConnection() });
            var dto = new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, FeatureOwnerSource = (SettingSource)7 };

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            Assert.That(result.Result.TheProblem()?.Detail, Is.EqualTo("The Feature Owner Field source must be one of: ConnectionDefault, Own. Nothing was saved."));
        }

        private void GivenThisInstanceCalls(string team, string teams, string portfolio, string portfolios, string feature = "Feature")
            => terminologyServiceMock.Setup(x => x.GetAll()).Returns(
            [
                new TerminologyEntry { Id = 1, Key = "team", DefaultValue = "Team", Value = team },
                new TerminologyEntry { Id = 2, Key = "teams", DefaultValue = "Teams", Value = teams },
                new TerminologyEntry { Id = 3, Key = "portfolio", DefaultValue = "Portfolio", Value = portfolio },
                new TerminologyEntry { Id = 4, Key = "portfolios", DefaultValue = "Portfolios", Value = portfolios },
                new TerminologyEntry { Id = 5, Key = "feature", DefaultValue = "Feature", Value = feature },
            ]);

        [Test]
        public async Task UpdatePortfolio_MovingToAnotherConnectionWhileOwningAFieldOfTheOldOne_IsRefused()
        {
            var dto = GivenAPortfolioOwningCausedByMovesToAConnectionHoldingParentLink();
            dto.ParentOverrideAdditionalFieldDefinitionId = 5;

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((result.Result as ObjectResult)?.StatusCode, Is.EqualTo(400));
                Assert.That(result.Result.TheProblem()?.Extensions["code"], Is.EqualTo("portfolio-field-not-on-connection"));
            }

            VerifyPortfolioSaved(Times.Never());
        }

        [Test]
        public async Task UpdatePortfolio_MovingToAnotherConnectionWhileOwningAFieldTheNewOneHas_IsAccepted()
        {
            var dto = GivenAPortfolioOwningCausedByMovesToAConnectionHoldingParentLink();
            dto.ParentOverrideAdditionalFieldDefinitionId = 7;

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdatePortfolio(1, dto);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        }

        private PortfolioSettingDto GivenAPortfolioOwningCausedByMovesToAConnectionHoldingParentLink()
        {
            var target = new WorkTrackingSystemConnection { Id = 2, Name = "Jira Treasury" };
            target.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 7, DisplayName = "Parent Link", Reference = "customfield_10014" });
            connectionReaderMock.Setup(x => x.Find(2)).Returns(target);
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, WorkTrackingSystemConnectionId = 1, StoredOn = AConnectionHoldingCausedBy() });
            return new PortfolioSettingDto { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 2, ParentOverrideSource = SettingSource.Own };
        }

        private static WorkTrackingSystemConnection AConnectionHoldingCausedBy()
        {
            var connection = new WorkTrackingSystemConnection { Id = 1, Name = "Jira" };
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 5, DisplayName = "Caused by", Reference = "customfield_10500" });
            return connection;
        }

        [Test]
        public async Task GetPortfolioSettings_NamesTheBlockedRuleSetThePortfolioIsEffectivelyUnder()
        {
            var portfolio = new Portfolio { Id = 12, Name = "Portfolio", StoredOn = new WorkTrackingSystemConnection() };
            portfolioRepoMock.Setup(x => x.OneWithoutForecasts(12)).Returns(portfolio);
            blockedItemServiceMock.Setup(x => x.GetEffectiveRuleSetJson(portfolio, portfolio.ItsConnection())).Returns("{\"effective\":true}");

            var result = await CreateSubject().GetPortfolioSettings(12);

            var dto = (result.Result as OkObjectResult)!.Value as PortfolioSettingDto;
            Assert.That(dto!.BlockedRuleSetJson, Is.EqualTo("{\"effective\":true}"));
        }

        [Test]
        public async Task GetPortfolioSettings_AsksWhichTeamsAreReadableForTheInvolvedTeamsThenTheOwningTeamUnderTheRequestsAbortToken()
        {
            using var aborted = new CancellationTokenSource();
            var involved = new Team { Id = 1, Name = "Involved" };
            var owning = new Team { Id = 2, Name = "Owning" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio", OwningTeam = owning, OwningTeamId = owning.Id, StoredOn = new WorkTrackingSystemConnection() };
            Hold(portfolio, new Feature(involved, 3));
            portfolioRepoMock.Setup(x => x.OneWithoutForecasts(42)).Returns(portfolio);
            var asked = new List<int>();
            var tokenSeen = CancellationToken.None;
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .Callback((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken token) =>
                {
                    asked.AddRange(ids);
                    tokenSeen = token;
                })
                .ReturnsAsync([involved.Id, owning.Id]);
            var subject = CreateSubject();
            subject.ControllerContext = new ControllerContext { HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext { RequestAborted = aborted.Token } };

            await subject.GetPortfolioSettings(42);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(asked, Is.EqualTo(new[] { involved.Id, owning.Id }));
                Assert.That(tokenSeen, Is.EqualTo(aborted.Token));
            }
        }

        [Test]
        public async Task GetPortfolio_AsksWhichTeamsAreReadableUnderTheRequestsAbortToken()
        {
            using var aborted = new CancellationTokenSource();
            var team = new Team { Id = 1, Name = "Team" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio" };
            Hold(portfolio, new Feature(team, 3));
            portfolioRepoMock.Setup(x => x.OneWithoutForecasts(42)).Returns(portfolio);
            var tokenSeen = CancellationToken.None;
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .Callback((ClaimsPrincipal _, IEnumerable<int> _, CancellationToken token) => tokenSeen = token)
                .ReturnsAsync([team.Id]);
            var subject = CreateSubject();
            subject.ControllerContext = new ControllerContext { HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext { RequestAborted = aborted.Token } };

            await subject.Get(42);

            Assert.That(tokenSeen, Is.EqualTo(aborted.Token));
        }

        [Test]
        public void GetPortfolioSize_PortfolioExists_ReturnsItsFeatureCountAgainstTheThreshold()
        {
            unitReaderMock.Setup(x => x.Exists(UnitId.ForPortfolio(42))).Returns(true);
            portfolioRepoMock.Setup(x => x.FeatureCountOf(42)).Returns(PortfolioSize.Threshold + 1);

            var result = CreateSubject().GetPortfolioSize(42);

            var size = (result.Result as OkObjectResult)?.Value as PortfolioSizeDto;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(size, Is.Not.Null);
                Assert.That(size.FeatureCount, Is.EqualTo(PortfolioSize.Threshold + 1));
                Assert.That(size.Threshold, Is.EqualTo(PortfolioSize.Threshold));
                Assert.That(size.IsOverThreshold, Is.True);
            }
        }

        [Test]
        public void GetPortfolioSize_NoSuchPortfolio_ReturnsNotFoundWithoutCounting()
        {
            unitReaderMock.Setup(x => x.Exists(UnitId.ForPortfolio(42))).Returns(false);

            var result = CreateSubject().GetPortfolioSize(42);

            Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());
            portfolioRepoMock.Verify(x => x.FeatureCountOf(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task DeletePortfolio_AsksForThePortfoliosUnitToBeDeletedUnderTheRequestsAbortToken_AndAnswersNoContent()
        {
            const int portfolioId = 12;
            using var aborted = new CancellationTokenSource();
            var subject = CreateSubject();
            subject.ControllerContext = new ControllerContext { HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext { RequestAborted = aborted.Token } };

            var result = await subject.DeletePortfolio(portfolioId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<NoContentResult>());
                unitLifecycleMock.Verify(x => x.Delete(UnitId.ForPortfolio(portfolioId), aborted.Token), Times.Once);
            }
        }

        [Test]
        public async Task DeletePortfolio_NoSuchPortfolio_AnswersNotFound()
        {
            const int portfolioId = 12;
            unitLifecycleMock
                .Setup(x => x.Delete(UnitId.ForPortfolio(portfolioId), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DeletionOutcome.UnitNotFound(UnitId.ForPortfolio(portfolioId)));

            var result = await CreateSubject().DeletePortfolio(portfolioId);

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        // Stands in for the settings service the way it answers for a stored Portfolio: the request's changes land
        // on the Portfolio the repository holds, so the rows here read what the controller made of the request.
        private UnitSaveOutcome SavedWith(int portfolioId, Action<Portfolio> applyRequestedSettings)
        {
            if (unitReaderMock.Object.FindUpperUnit(portfolioId) is not { } stored)
            {
                return new UnitSaveOutcome.UnitToSaveNotFound(UnitId.ForPortfolio(portfolioId));
            }

            applyRequestedSettings(stored);
            return new UnitSaveOutcome.UnitSaved(UnitId.ForPortfolio(portfolioId));
        }

        private void VerifyPortfolioSaved(Times times)
            => unitSettingsMock.Verify(x => x.SavePortfolio(It.IsAny<int>(), It.IsAny<Action<Portfolio>>(), It.IsAny<CancellationToken>()), times);

        private PortfolioController CreateSubject()
        {
            return new PortfolioController(new UnitController(null!, new UpperUnitEndpoints(
                portfolioRepoMock.Object,
                unitReaderMock.Object,
                connectionReaderMock.Object,
                unitStoreMock.Object,
                unitSettingsMock.Object,
                rbacAdministrationServiceMock.Object,
                FeatureOrderingTestHelper.FollowingTheTracker(),
                blockedItemServiceMock.Object,
                unitLifecycleMock.Object,
                TestToday.Clock,
                new OwnerSettingRefusals(connectionReaderMock.Object, terminologyServiceMock.Object),
                defaultSizeGuessStore,
                TheFeaturesOfTheRepositoryPortfolios(),
                upperUnitStartsOverMock.Object,
                Lighthouse.Backend.Tests.TestDoubles.ItemsBelowTheArrangedFeatures.Over(() => arrangedFeatures),
                new UnitsOpenToReaderLookup(rbacAdministrationServiceMock.Object, unitReaderMock.Object)
            ), unitReaderMock.Object, null!, null!, null!));
        }

        private IFeatureRepository TheFeaturesOfTheRepositoryPortfolios()
        {
            var features = new Mock<IFeatureRepository>();
            features.Setup(x => x.FeaturesOfUpperUnit(It.IsAny<int>())).Returns((int id) => [.. FeaturesHeldBy(id)]);
            features.Setup(x => x.FeaturesOfUpperUnitWithoutTheirUpperUnits(It.IsAny<int>())).Returns((int id) => [.. FeaturesHeldBy(id)]);
            features.Setup(x => x.EveryFeatureOfPortfolio(It.IsAny<int>())).Returns((int id) => [.. FeaturesHeldBy(id)]);
            return features.Object;
        }

        private static List<Portfolio> GetTestPortfolios()
        {
            return
            [
                new Portfolio { Id = 12, Name = "Foo" },
                new Portfolio { Id = 42, Name = "Bar" }
            ];
        }

    }
}
