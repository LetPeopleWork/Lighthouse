using Lighthouse.Backend.Tests.TestDoubles;
using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.DTO.Archived;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API
{
    public class DeliveriesControllerArchiveTest
    {
        private Delivery? deliveryShown;


        private const int DeliveryId = 42;
        private const int PortfolioId = 7;

        private Mock<IDeliveryRepository> deliveryRepositoryMock;
        private Mock<IUnitReader> unitReaderMock;
        private Mock<ILicenseService> licenseServiceMock;
        private Mock<IDeliveryRuleService> deliveryRuleServiceMock;
        private Mock<IRbacAdministrationService> rbacAdministrationServiceMock;
        private Mock<IDeliveryMetricSnapshotRepository> deliveryMetricSnapshotRepositoryMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;

        [SetUp]
        public void Setup()
        {
            deliveryRepositoryMock = new Mock<IDeliveryRepository>();
            unitReaderMock = new Mock<IUnitReader>();
            unitReaderMock.Setup(x => x.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns(UnitNames.None);
            licenseServiceMock = new Mock<ILicenseService>();
            deliveryRuleServiceMock = new Mock<IDeliveryRuleService>();
            rbacAdministrationServiceMock = new Mock<IRbacAdministrationService>();
            deliveryMetricSnapshotRepositoryMock = new Mock<IDeliveryMetricSnapshotRepository>();
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();

            blackoutPeriodServiceMock
                .Setup(x => x.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(new List<BlackoutPeriod>());

            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);

            deliveryRepositoryMock.Setup(x => x.GetUpperUnitId(DeliveryId)).Returns(PortfolioId);

            rbacAdministrationServiceMock
                .Setup(x => x.CanSatisfyRequirementAsync(
                    It.IsAny<ClaimsPrincipal>(),
                    It.IsAny<RbacGuardRequirement>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
        }

        [Test]
        public async Task ArchiveDelivery_WithWriteAccessAndLicense_MarksTheDeliveryArchivedAndSaves()
        {
            var delivery = GivenDelivery();
            var closureRecord = GivenClosureRecord();

            var result = await CreateSubject().ArchiveDelivery(DeliveryId, null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.TypeOf<OkResult>());
                Assert.That(delivery.ArchivedOn, Is.EqualTo(TestToday.AmbientAsUtcMidnight));
                Assert.That(closureRecord.ArchivedOn, Is.EqualTo(TestToday.AmbientAsUtcMidnight));
            }

            deliveryRepositoryMock.Verify(x => x.GetOrCreateClosureRecord(DeliveryId), Times.Once);
            deliveryRepositoryMock.Verify(x => x.Save(), Times.Once);
        }

        [Test]
        public async Task ArchiveDelivery_PinsWhatTheProjectorReadsForToday()
        {
            var delivery = GivenDelivery();
            var closureRecord = GivenClosureRecord();

            var expected = new DeliveryMetricValuesProjector(blackoutPeriodServiceMock.Object)
                .Project(ContentsOfADelivery.Of(delivery), TestToday.Ambient, UnitNames.None);

            await CreateSubject().ArchiveDelivery(DeliveryId, null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(closureRecord.TargetDateAtClosure, Is.EqualTo(expected.TargetDate));
                Assert.That(closureRecord.TotalWork, Is.EqualTo(expected.TotalWork));
                Assert.That(closureRecord.DoneWork, Is.EqualTo(expected.DoneWork));
                Assert.That(closureRecord.RemainingWork, Is.EqualTo(expected.RemainingWork));
                Assert.That(closureRecord.EstimatedItemCount, Is.EqualTo(expected.EstimatedItemCount));
                Assert.That(closureRecord.LikelihoodPercentage, Is.EqualTo(expected.LikelihoodPercentage));
                Assert.That(closureRecord.WhenDistributionJson, Is.EqualTo(expected.WhenDistributionJson));
                Assert.That(closureRecord.FeatureBreakdownJson, Is.EqualTo(expected.FeatureBreakdownJson));
                Assert.That(closureRecord.HasSufficientData, Is.EqualTo(expected.HasSufficientData));
                Assert.That(closureRecord.TeamsWithoutForecastJson, Is.EqualTo(expected.TeamsWithoutForecastJson));
                Assert.That(closureRecord.SelectionMode, Is.EqualTo(expected.SelectionMode));
                Assert.That(closureRecord.RuleDefinitionJson, Is.EqualTo(expected.RuleDefinitionJson));
                Assert.That(closureRecord.RuleSchemaVersion, Is.EqualTo(expected.RuleSchemaVersion));
            }
        }

        [Test]
        public async Task ArchiveDelivery_OfARuleBasedDeliveryWithGuessedAndUnforecastWork_PinsTheRuleTheGuessAndTheUnitLeftOut()
        {
            var delivery = GivenDelivery();
            delivery.SelectFeaturesByRule(DeliveryRuleSet.Of("and", [new WorkItemRuleCondition { FieldKey = "feature.name", Operator = "equals", Value = "Feature" }]));
            var feature = ContentsOfADelivery.Of(delivery).Features.Single();
            feature.IsUsingDefaultFeatureSize = true;
            feature.FeatureWork.Add(new FeatureWork { TeamId = 2, TotalWorkItems = 3, RemainingWorkItems = 3 });
            unitReaderMock.Setup(x => x.NamesOf(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns(new UnitNames(new Dictionary<int, string> { { 2, "Checkout" } }));
            var closureRecord = GivenClosureRecord();

            await CreateSubject().ArchiveDelivery(DeliveryId, null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(closureRecord.EstimatedItemCount, Is.EqualTo(13));
                Assert.That(closureRecord.TeamsWithoutForecastJson, Is.EqualTo("[\"Checkout\"]"));
                Assert.That(closureRecord.SelectionMode, Is.EqualTo(DeliverySelectionMode.RuleBased));
                Assert.That(closureRecord.RuleDefinitionJson, Is.Not.Null.And.Contains("feature.name"));
                Assert.That(closureRecord.RuleSchemaVersion, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task ArchiveDelivery_WithoutALicense_IsRefusedAndNothingIsWritten()
        {
            var delivery = GivenDelivery();
            GivenClosureRecord();
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(false);

            var result = await CreateSubject().ArchiveDelivery(DeliveryId, null);
            var refusal = result as ObjectResult;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Is.Not.Null);
                Assert.That(refusal?.StatusCode, Is.EqualTo(403));
                Assert.That(delivery.ArchivedOn, Is.Null);
            }

            deliveryRepositoryMock.Verify(x => x.Save(), Times.Never);
        }

        [Test]
        public async Task ArchiveDelivery_WithoutPortfolioWrite_ReturnsForbidden()
        {
            var delivery = GivenDelivery();
            GivenClosureRecord();
            GivenNoWriteAccess();

            var result = await CreateSubject().ArchiveDelivery(DeliveryId, null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<ForbidResult>());
                Assert.That(delivery.ArchivedOn, Is.Null);
            }

            deliveryRepositoryMock.Verify(x => x.Save(), Times.Never);
        }

        [Test]
        public async Task ArchiveDelivery_ForAnUnknownDelivery_ReturnsNotFound()
        {
            deliveryRepositoryMock.Setup(x => x.GetUpperUnitId(DeliveryId)).Returns((int?)null);

            var result = await CreateSubject().ArchiveDelivery(DeliveryId, null);

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void ArchiveDelivery_WhenAlreadyArchived_IsRefusedByTheAggregate()
        {
            var delivery = GivenDelivery();
            delivery.Archive(TestToday.AmbientAsUtcMidnight);
            GivenClosureRecord();

            var controller = CreateSubject();

            Assert.That(async () => await controller.ArchiveDelivery(DeliveryId, null),
                Throws.InstanceOf<DeliveryArchivedException>());
            deliveryRepositoryMock.Verify(x => x.Save(), Times.Never);
        }

        [Test]
        public async Task ArchiveDelivery_WithAClientToken_PutsTheTokenOnTheEdit()
        {
            var delivery = GivenDelivery();
            GivenClosureRecord();
            var clientToken = Guid.NewGuid();

            await CreateSubject().ArchiveDelivery(DeliveryId, new ArchiveDeliveryRequest { ConcurrencyToken = clientToken });

            deliveryRepositoryMock.Verify(x => x.ApplyConcurrencyTokenForEdit(delivery, clientToken), Times.Once);
        }

        [Test]
        public async Task UnarchiveDelivery_PutsTheDeliveryBackOnTheActiveList()
        {
            var delivery = GivenArchivedDelivery();

            var result = await CreateSubject().UnarchiveDelivery(DeliveryId, null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.TypeOf<OkResult>());
                Assert.That(delivery.ArchivedOn, Is.Null);
            }

            deliveryRepositoryMock.Verify(x => x.Save(), Times.Once);
        }

        [Test]
        public async Task UnarchiveDelivery_WithoutALicense_StillSucceeds()
        {
            var delivery = GivenArchivedDelivery();
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(false);

            var result = await CreateSubject().UnarchiveDelivery(DeliveryId, null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.TypeOf<OkResult>());
                Assert.That(delivery.ArchivedOn, Is.Null);
            }
        }

        [Test]
        public async Task UnarchiveDelivery_LeavesThePinnedRecordWhereItIs()
        {
            GivenArchivedDelivery();

            await CreateSubject().UnarchiveDelivery(DeliveryId, null);

            deliveryRepositoryMock.Verify(x => x.GetOrCreateClosureRecord(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public void UnarchiveDelivery_WhenNotArchived_IsRefusedByTheAggregate()
        {
            GivenDelivery();

            var controller = CreateSubject();

            Assert.That(async () => await controller.UnarchiveDelivery(DeliveryId, null),
                Throws.InstanceOf<DeliveryArchivedException>());
            deliveryRepositoryMock.Verify(x => x.Save(), Times.Never);
        }

        [Test]
        public async Task UnarchiveDelivery_WithoutPortfolioWrite_ReturnsForbidden()
        {
            var delivery = GivenArchivedDelivery();
            GivenNoWriteAccess();

            var result = await CreateSubject().UnarchiveDelivery(DeliveryId, null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<ForbidResult>());
                Assert.That(delivery.ArchivedOn, Is.Not.Null);
            }
        }

        [Test]
        public async Task UnarchiveDelivery_ForAnUnknownDelivery_ReturnsNotFound()
        {
            deliveryRepositoryMock.Setup(x => x.GetUpperUnitId(DeliveryId)).Returns((int?)null);

            var result = await CreateSubject().UnarchiveDelivery(DeliveryId, null);

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task UnarchiveDelivery_WithAClientToken_PutsTheTokenOnTheEdit()
        {
            var delivery = GivenArchivedDelivery();
            var clientToken = Guid.NewGuid();

            await CreateSubject().UnarchiveDelivery(DeliveryId, new ArchiveDeliveryRequest { ConcurrencyToken = clientToken });

            deliveryRepositoryMock.Verify(x => x.ApplyConcurrencyTokenForEdit(delivery, clientToken), Times.Once);
        }

        [Test]
        public async Task GetByPortfolio_ArchivedDelivery_IsListedAmongTheArchivedAndNotAmongTheActive()
        {
            var delivery = GivenArchivedDelivery();
            deliveryRepositoryMock.Setup(x => x.GetByUpperUnit(PortfolioId)).Returns([delivery]);
            deliveryRepositoryMock.Setup(x => x.GetClosureRecordsByDelivery(It.IsAny<IEnumerable<int>>()))
                .Returns(new Dictionary<int, DeliveryClosureRecord> { [DeliveryId] = new() { DeliveryId = DeliveryId, ArchivedOn = TestToday.AmbientAsUtcMidnight } });
            deliveryMetricSnapshotRepositoryMock.Setup(x => x.GetSnapshotCountsByDelivery(It.IsAny<IEnumerable<int>>())).Returns(new Dictionary<int, int>());

            var result = await CreateSubject().GetByUpperUnit(PortfolioId);
            var listed = (PortfolioDeliveriesDto)((OkObjectResult)result).Value!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed.Active, Is.Empty);
                Assert.That(listed.Archived, Has.Count.EqualTo(1));
                Assert.That(listed.Archived[0].Id, Is.EqualTo(DeliveryId));
                Assert.That(listed.Archived[0].Name, Is.EqualTo("Q1 Release"));
                Assert.That(listed.Archived[0].ArchivedOn, Is.EqualTo(TestToday.AmbientAsUtcMidnight));
            }
        }

        private void GivenNoWriteAccess()
        {
            rbacAdministrationServiceMock
                .Setup(x => x.CanSatisfyRequirementAsync(
                    It.IsAny<ClaimsPrincipal>(),
                    RbacGuardRequirement.PortfolioWrite,
                    PortfolioId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
        }

        private Delivery GivenDelivery()
        {
            var delivery = DeliveryWithForecastableWork();
            deliveryRepositoryMock.Setup(x => x.GetById(DeliveryId)).Returns(delivery);
            deliveryShown = delivery;
            deliveryRepositoryMock.Setup(x => x.GetByIdForUpdate(DeliveryId)).Returns(delivery);
            return delivery;
        }

        private Delivery GivenArchivedDelivery()
        {
            var delivery = GivenDelivery();
            delivery.Archive(TestToday.AmbientAsUtcMidnight);
            return delivery;
        }

        private DeliveryClosureRecord GivenClosureRecord()
        {
            var closureRecord = new DeliveryClosureRecord { DeliveryId = DeliveryId };
            deliveryRepositoryMock.Setup(x => x.GetOrCreateClosureRecord(DeliveryId)).Returns(closureRecord);
            return closureRecord;
        }

        private static Delivery DeliveryWithForecastableWork()
        {
            var team = new Team { Id = 1, Name = "Team" };

            var forecast = new WhenForecast { TeamId = team.Id };
            forecast.GetType()
                .GetMethod("SetSimulationResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
                .Invoke(forecast, [new Dictionary<int, int> { { 10, 40 }, { 20, 60 } }]);

            var feature = new Feature { Id = 1, Name = "Feature", Order = "1000", Type = "Epic", State = "New" };
            ForecastsArrangedForTheFeatures.CompletionRowsOf(feature).Add(forecast);
            feature.FeatureWork.Add(new FeatureWork { TeamId = team.Id, TotalWorkItems = 10, RemainingWorkItems = 4 });

            var delivery = new Delivery("Q1 Release", TestToday.AFutureDate, PortfolioId) { Id = DeliveryId };
            delivery.Hold([feature]);
            return delivery;
        }

        private DeliveriesController CreateSubject()
        {
            return new DeliveriesController(
                deliveryRepositoryMock.Object,
                unitReaderMock.Object,
                licenseServiceMock.Object,
                deliveryRuleServiceMock.Object,
                rbacAdministrationServiceMock.Object,
                deliveryMetricSnapshotRepositoryMock.Object,
                new DeliveryMetricValuesProjector(blackoutPeriodServiceMock.Object),
                TestToday.Clock,
                Mock.Of<IDeliverySourceResolver>(),
                ContentsOfADelivery.ReadFrom(() => [deliveryShown!]),
                new Lighthouse.Backend.Tests.TestDoubles.FeaturesHeldByTheUpperUnits(_ => []).AsTrackedRepository(),
                TestDoubles.ConnectionsOfTheUnitsRead.Of(unitReaderMock),
                Mock.Of<IOrganisationStructureQuery>(),
                OpenToTheReader.EveryUnitOf(unitReaderMock.Object));
        }
    }
}
