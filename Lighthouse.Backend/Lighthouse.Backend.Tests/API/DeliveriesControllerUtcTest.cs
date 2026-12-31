using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.DTO.Archived;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class DeliveriesControllerUtcTest
    {
        private List<Delivery> deliveriesShown = [];

        private List<Delivery> Shown(IEnumerable<Delivery> deliveries)
        {
            deliveriesShown = [.. deliveries];
            return deliveriesShown;
        }

        private Mock<IDeliveryRepository> deliveryRepository;
        private Mock<IUnitReader> unitReader;
        private Mock<ILicenseService> licenseService;
        private Mock<IRbacAdministrationService> rbacAdministrationService;
        private Mock<IDeliveryMetricSnapshotRepository> deliveryMetricSnapshotRepository;
        private DeliveriesController subject;

        /// <summary>
        /// One wall-clock reading, read two ways. Left without a zone it is relabelled as UTC and names
        /// the instant it reads as; called a local time it names an instant the instance zone's offset
        /// away from that. The two only coincide on a host sitting at UTC, which is why the backend test
        /// host is pinned to a zone that is not (lighthouse.runsettings).
        /// </summary>
        private static readonly DateTime AWallClockReading = DateTime.SpecifyKind(TestToday.FrozenNow.UtcDateTime.Date.AddDays(30).AddHours(10), DateTimeKind.Unspecified);

        private static readonly DateTime TheSameReadingLabelledUtc = DateTime.SpecifyKind(AWallClockReading, DateTimeKind.Utc);

        private static readonly TimeSpan WhatTheInstanceZoneAddsThatDay = TimeZoneInfo.Local.GetUtcOffset(AWallClockReading);

        private static DateTime TheInstantThatReadingNamesLocally => TheSameReadingLabelledUtc - WhatTheInstanceZoneAddsThatDay;

        [SetUp]
        public void Setup()
        {
            deliveryRepository = new Mock<IDeliveryRepository>();
            unitReader = new Mock<IUnitReader>();
            unitReader.Setup(x => x.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns(UnitNames.None);
            licenseService = new Mock<ILicenseService>();
            rbacAdministrationService = new Mock<IRbacAdministrationService>();
            deliveryMetricSnapshotRepository = new Mock<IDeliveryMetricSnapshotRepository>();

            deliveryMetricSnapshotRepository
                .Setup(x => x.GetSnapshotCountsByDelivery(It.IsAny<IEnumerable<int>>()))
                .Returns(new Dictionary<int, int>());

            rbacAdministrationService
                .Setup(x => x.CanSatisfyRequirementAsync(
                    It.IsAny<ClaimsPrincipal>(),
                    It.IsAny<RbacGuardRequirement>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            subject = new DeliveriesController(
                deliveryRepository.Object,
                unitReader.Object,
                licenseService.Object,
                Mock.Of<IDeliveryRuleService>(),
                rbacAdministrationService.Object,
                deliveryMetricSnapshotRepository.Object,
                new DeliveryMetricValuesProjector(Mock.Of<IBlackoutPeriodService>()),
                TestToday.Clock,
                Mock.Of<IDeliverySourceResolver>(),
                ContentsOfADelivery.ReadFrom(() => deliveriesShown),
                new Lighthouse.Backend.Tests.TestDoubles.FeaturesHeldByTheUpperUnits(_ => []).AsTrackedRepository(),
                TestDoubles.ConnectionsOfTheUnitsRead.Of(unitReader),
                Mock.Of<IOrganisationStructureQuery>(),
                OpenToTheReader.EveryUnitOf(unitReader.Object));
        }

        [Test]
        public async Task CreateDelivery_WithUtcDate_StoresUtcDate()
        {
            // Arrange
            var portfolioId = 1;
            var futureDate = TestToday.FrozenNow.UtcDateTime.AddDays(30);
            var request = new UpdateDeliveryRequest
            {
                Name = "Test Delivery",
                Date = futureDate,
                FeatureIds = new List<int>()
            };

            unitReader.Setup(x => x.FindUpperUnit(portfolioId))
                .Returns(new Portfolio { Id = portfolioId, Name = "Test Portfolio" });
            licenseService.Setup(x => x.CanUsePremiumFeatures()).Returns(true);

            Delivery? capturedDelivery = null;
            deliveryRepository.Setup(x => x.Add(It.IsAny<Delivery>()))
                .Callback<Delivery>(d => capturedDelivery = d);

            // Act
            await subject.CreateDelivery(portfolioId, request);

            // Assert
            using (Assert.EnterMultipleScope())
            {
                Assert.That(capturedDelivery, Is.Not.Null);

                Assert.That(capturedDelivery.Date.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(capturedDelivery.Date, Is.EqualTo(futureDate));
            }

        }

        [Test]
        public async Task CreateDelivery_WithUnspecifiedKindDate_ConvertsToUtc()
        {
            // Arrange
            var portfolioId = 1;
            var futureDate = AWallClockReading;
            var request = new UpdateDeliveryRequest
            {
                Name = "Test Delivery",
                Date = futureDate,
                FeatureIds = new List<int>()
            };

            unitReader.Setup(x => x.FindUpperUnit(portfolioId))
                .Returns(new Portfolio { Id = portfolioId, Name = "Test Portfolio" });
            licenseService.Setup(x => x.CanUsePremiumFeatures()).Returns(true);

            Delivery? capturedDelivery = null;
            deliveryRepository.Setup(x => x.Add(It.IsAny<Delivery>()))
                .Callback<Delivery>(d => capturedDelivery = d);

            // Act
            await subject.CreateDelivery(portfolioId, request);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(capturedDelivery, Is.Not.Null);
                Assert.That(capturedDelivery.Date.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(capturedDelivery.Date, Is.EqualTo(TheSameReadingLabelledUtc),
                    "a reading the browser left without a zone is relabelled, not converted - converting it would move the delivery date by the length of the instance zone's offset.");
            }

        }

        [Test]
        public async Task CreateDelivery_WithLocalDate_ConvertsToUtc()
        {
            // Arrange
            var portfolioId = 1;
            var localDate = DateTime.SpecifyKind(AWallClockReading, DateTimeKind.Local);
            var request = new UpdateDeliveryRequest
            {
                Name = "Test Delivery",
                Date = localDate,
                FeatureIds = new List<int>()
            };

            unitReader.Setup(x => x.FindUpperUnit(portfolioId))
                .Returns(new Portfolio { Id = portfolioId, Name = "Test Portfolio" });
            licenseService.Setup(x => x.CanUsePremiumFeatures()).Returns(true);

            Delivery? capturedDelivery = null;
            deliveryRepository.Setup(x => x.Add(It.IsAny<Delivery>()))
                .Callback<Delivery>(d => capturedDelivery = d);

            // Act
            await subject.CreateDelivery(portfolioId, request);

            // Assert
            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatTheInstanceZoneAddsThatDay, Is.Not.EqualTo(TimeSpan.Zero),
                    "on a test host sitting at UTC a converted reading and a relabelled one are the same instant, and this would pass either way.");
                Assert.That(capturedDelivery, Is.Not.Null);
                Assert.That(capturedDelivery.Date.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(capturedDelivery.Date, Is.EqualTo(TheInstantThatReadingNamesLocally));
            }
        }

        [Test]
        public async Task UpdateDelivery_WithUtcDate_StoresUtcDate()
        {
            // Arrange
            var deliveryId = 1;
            var futureDate = TestToday.FrozenNow.UtcDateTime.AddDays(30);
            var request = new UpdateDeliveryRequest
            {
                Name = "Updated Delivery",
                Date = futureDate,
                FeatureIds = new List<int>()
            };

            var existingDelivery = new Delivery("Old Name", TestToday.FrozenNow.UtcDateTime.AddDays(60), 1);
            deliveryRepository.Setup(x => x.GetByIdForUpdate(deliveryId))
                .Returns(existingDelivery);

            // Act
            await subject.UpdateDelivery(deliveryId, request);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(existingDelivery.Date.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(existingDelivery.Date, Is.EqualTo(futureDate));
            }

        }

        [Test]
        public async Task UpdateDelivery_WithUnspecifiedKindDate_ConvertsToUtc()
        {
            // Arrange
            var deliveryId = 1;
            var futureDate = AWallClockReading;
            var request = new UpdateDeliveryRequest
            {
                Name = "Updated Delivery",
                Date = futureDate,
                FeatureIds = new List<int>()
            };

            var existingDelivery = new Delivery("Old Name", TestToday.FrozenNow.UtcDateTime.AddDays(60), 1);
            deliveryRepository.Setup(x => x.GetByIdForUpdate(deliveryId))
                .Returns(existingDelivery);

            // Act
            await subject.UpdateDelivery(deliveryId, request);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(existingDelivery.Date.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(existingDelivery.Date, Is.EqualTo(TheSameReadingLabelledUtc),
                    "a reading the browser left without a zone is relabelled, not converted - converting it would move the delivery date by the length of the instance zone's offset.");
            }

        }

        [Test]
        public async Task UpdateDelivery_WithLocalDate_ConvertsToUtc()
        {
            // Arrange
            var deliveryId = 1;
            var localDate = DateTime.SpecifyKind(AWallClockReading, DateTimeKind.Local);
            var request = new UpdateDeliveryRequest
            {
                Name = "Updated Delivery",
                Date = localDate,
                FeatureIds = new List<int>()
            };

            var existingDelivery = new Delivery("Old Name", TestToday.FrozenNow.UtcDateTime.AddDays(60), 1);
            deliveryRepository.Setup(x => x.GetByIdForUpdate(deliveryId))
                .Returns(existingDelivery);

            // Act
            await subject.UpdateDelivery(deliveryId, request);

            // Assert
            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatTheInstanceZoneAddsThatDay, Is.Not.EqualTo(TimeSpan.Zero),
                    "on a test host sitting at UTC a converted reading and a relabelled one are the same instant, and this would pass either way.");
                Assert.That(existingDelivery.Date.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(existingDelivery.Date, Is.EqualTo(TheInstantThatReadingNamesLocally));
            }
        }

        [Test]
        public async Task GetByPortfolio_ReturnsDeliveriesWithUtcDates()
        {
            // Arrange
            var portfolioId = 1;
            var deliveries = new List<Delivery>
            {
                new Delivery("Delivery 1", TestToday.FrozenNow.UtcDateTime.AddDays(30), portfolioId),
                new Delivery("Delivery 2", TestToday.FrozenNow.UtcDateTime.AddDays(60), portfolioId)
            };

            deliveryRepository.Setup(x => x.GetByUpperUnit(portfolioId))
                .Returns(Shown(deliveries));

            // Act
            var result = await subject.GetByUpperUnit(portfolioId) as OkObjectResult;

            // Assert
            Assert.That(result, Is.Not.Null);
            var dtos = (result.Value as PortfolioDeliveriesDto ?? throw new NullReferenceException("Deliveries is null")).Active;

            foreach (var dto in dtos)
            {
                Assert.That(dto.Date.Kind, Is.EqualTo(DateTimeKind.Utc),
                    $"Delivery '{dto.Name}' date should be in UTC");
            }
        }
    }
}
