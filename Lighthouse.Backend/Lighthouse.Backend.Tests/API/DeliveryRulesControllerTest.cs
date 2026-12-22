using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class DeliveryRulesControllerTest
    {
        private readonly List<Feature> arrangedFeatures = [];

        private void Hold(Portfolio portfolio, Feature feature)
        {
            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        private List<Feature> FeaturesHeldBy(int portfolioId) => [.. arrangedFeatures.Where(feature => feature.UpperUnits.Exists(owner => owner.Id == portfolioId))];

        private Mock<IUnitReader> unitReaderMock;
        private Mock<IDeliveryRuleService> deliveryRuleServiceMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private DeliveryRulesController subject;

        [SetUp]
        public void SetUp()
        {
            arrangedFeatures.Clear();

            unitReaderMock = new Mock<IUnitReader>();
            unitReaderMock.Setup(reader => reader.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns(UnitNames.None);
            deliveryRuleServiceMock = new Mock<IDeliveryRuleService>();
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);

            subject = new DeliveryRulesController(
                unitReaderMock.Object,
                deliveryRuleServiceMock.Object,
                blackoutPeriodServiceMock.Object,
                Mock.Of<Lighthouse.Backend.Modules.WorkItems.Contracts.IBlockedItemService>(),
                TestToday.Clock,
                new ForecastsArrangedForTheFeatures(),
                new Lighthouse.Backend.Tests.TestDoubles.FeaturesHeldByTheUpperUnits(id => FeaturesHeldBy(id)),
                TestDoubles.ConnectionsOfTheUnitsRead.Of(unitReaderMock),
                OpenToTheReader.EveryUnitOf(unitReaderMock.Object));
        }

        [Test]
        public void GetSchema_PortfolioNotFound_ReturnsNotFound()
        {
            unitReaderMock.Setup(r => r.FindUpperUnit(1)).Returns((Portfolio?)null);

            var result = subject.GetSchema(1);

            Assert.That(result, Is.TypeOf<NotFoundObjectResult>());
        }

        [Test]
        public void GetSchema_ValidPortfolio_ReturnsSchema()
        {
            var portfolio = CreateTestPortfolio();
            var schema = new WorkItemRuleSchema
            {
                Fields = [new WorkItemRuleFieldDefinition { FieldKey = "feature.type", DisplayName = "Type" }],
                Operators = ["equals", "notEquals", "contains"],
                MaxRules = 20,
                MaxValueLength = 500
            };
            
            unitReaderMock.Setup(r => r.FindUpperUnit(1)).Returns(portfolio);
            deliveryRuleServiceMock.Setup(s => s.GetRuleSchema(portfolio.ItsConnection())).Returns(schema);

            var result = subject.GetSchema(1);

            Assert.That(result, Is.TypeOf<OkObjectResult>());
            var okResult = (OkObjectResult)result;
            Assert.That(okResult.Value, Is.EqualTo(schema));
        }

        [Test]
        public async Task Validate_PortfolioNotFound_ReturnsNotFound()
        {
            unitReaderMock.Setup(r => r.FindUpperUnit(1)).Returns((Portfolio?)null);
            var request = new ValidateDeliveryRulesRequest { Rules = [] };

            var result = await subject.Validate(1, request);

            Assert.That(result, Is.TypeOf<NotFoundObjectResult>());
        }

        [Test]
        public async Task Validate_InvalidRules_ReturnsBadRequest()
        {
            var portfolio = CreateTestPortfolio();
            unitReaderMock.Setup(r => r.FindUpperUnit(1)).Returns(portfolio);
            
            deliveryRuleServiceMock
                .Setup(s => s.GetMatchingFeaturesForRuleset(It.IsAny<WorkItemRuleSet>(), It.IsAny<IEnumerable<Feature>>()))
                .Returns([]);

            var request = new ValidateDeliveryRulesRequest { Rules = [] };
            var result = await subject.Validate(1, request);
            
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
                var badResult = (BadRequestObjectResult)result;
                Assert.That(badResult.Value, Is.TypeOf<List<FeatureDto>>());
                var response = (List<FeatureDto>)badResult.Value!;
                
                Assert.That(response, Is.Empty);
            }
        }

        [Test]
        public async Task Validate_ValidRules_ReturnsMatchingFeatures()
        {
            var portfolio = CreateTestPortfolio();
            var feature = CreateTestFeature();
            Hold(portfolio, feature);
            
            unitReaderMock.Setup(r => r.FindUpperUnit(1)).Returns(portfolio);
            
            deliveryRuleServiceMock
                .Setup(s => s.GetMatchingFeaturesForRuleset(It.IsAny<WorkItemRuleSet>(), It.IsAny<IEnumerable<Feature>>()))
                .Returns([feature]);

            var request = new ValidateDeliveryRulesRequest
            {
                Rules = [new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "equals", Value = "Feature" }]
            };
            var result = await subject.Validate(1, request);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.TypeOf<OkObjectResult>());
                var okResult = (OkObjectResult)result;
                Assert.That(okResult.Value, Is.TypeOf<List<FeatureDto>>());
                var response = (List<FeatureDto>)okResult.Value!;
                
                Assert.That(response, Has.Count.EqualTo(1));
            }
        }

        private static Portfolio CreateTestPortfolio()
        {
            return new Portfolio
            {
                Id = 1,
                Name = "Test Portfolio",
                StoredOn = new WorkTrackingSystemConnection()
            };
        }

        private static Feature CreateTestFeature()
        {
            return new Feature
            {
                Id = 1,
                ReferenceId = "F-1",
                Name = "Test Feature",
                Type = "Feature",
                State = "In Progress"
            };
        }

        [Test]
        public void GetSchema_HasPortfolioWriteRbacGuardAttribute()
        {
            var method = typeof(DeliveryRulesController).GetMethod(nameof(DeliveryRulesController.GetSchema));
            var attribute = method?
                .GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(attribute, Is.Not.Null);
                Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.PortfolioWrite));
                Assert.That(attribute.ScopeIdRouteKey, Is.EqualTo("portfolioId"));
            }
        }

        [Test]
        public void Validate_HasPortfolioWriteRbacGuardAttribute()
        {
            var method = typeof(DeliveryRulesController).GetMethod(nameof(DeliveryRulesController.Validate));
            var attribute = method?
                .GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(attribute, Is.Not.Null);
                Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.PortfolioWrite));
                Assert.That(attribute.ScopeIdRouteKey, Is.EqualTo("portfolioId"));
            }
        }
    }
}
