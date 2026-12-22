using System.Reflection;
using System.Runtime.ExceptionServices;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.DTO.Archived;
using Lighthouse.Backend.API.Filters;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;
using System.Security.Claims;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class DeliveryRuleSetRefusalTest
    {
        private const int PortfolioId = 3;
        private const int DeliveryId = 42;
        private const string NeedsACondition = "At least one rule condition is required for rule-based selection";
        private const string NeedsPremium = "Rule-based delivery selection requires a premium license";
        private const string NeedsAName = "Name is required";
        private const string NeedsAFutureDate = "Delivery date must be in the future";

        private Mock<IDeliveryRepository> deliveryRepository;
        private Mock<IUnitReader> unitReader;
        private Mock<ILicenseService> licenseService;
        private Mock<IDeliveryRuleService> deliveryRuleService;
        private Mock<IRbacAdministrationService> rbacAdministrationService;
        private Mock<IDeliveryMetricSnapshotRepository> metricSnapshots;
        private Mock<IBlackoutPeriodService> blackoutPeriods;
        private Delivery? added;

        [SetUp]
        public void Setup()
        {
            added = null;
            deliveryRepository = new Mock<IDeliveryRepository>();
            deliveryRepository.Setup(x => x.Add(It.IsAny<Delivery>())).Callback<Delivery>(delivery => added = delivery);
            unitReader = new Mock<IUnitReader>();
            unitReader.Setup(x => x.FindUpperUnit(It.IsAny<int>())).Returns(new Portfolio { Id = PortfolioId, Name = "Lighthouse" });
            unitReader.Setup(x => x.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns(UnitNames.None);
            licenseService = new Mock<ILicenseService>();
            licenseService.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            deliveryRuleService = new Mock<IDeliveryRuleService>();
            deliveryRuleService
                .Setup(x => x.GetMatchingFeaturesForRuleset(It.IsAny<WorkItemRuleSet>(), It.IsAny<IEnumerable<Feature>>()))
                .Returns([]);
            rbacAdministrationService = new Mock<IRbacAdministrationService>();
            rbacAdministrationService
                .Setup(x => x.CanSatisfyRequirementAsync(
                    It.IsAny<ClaimsPrincipal>(),
                    It.IsAny<RbacGuardRequirement>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            metricSnapshots = new Mock<IDeliveryMetricSnapshotRepository>();
            metricSnapshots
                .Setup(x => x.GetSnapshotCountsByDelivery(It.IsAny<IEnumerable<int>>()))
                .Returns(new Dictionary<int, int>());
            blackoutPeriods = new Mock<IBlackoutPeriodService>();
            blackoutPeriods
                .Setup(x => x.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(new List<BlackoutPeriod>());
        }

        [Test]
        public void ARuleSetWithoutConditions_IsRefusedWithTheTextAtLeastOneRuleConditionIsRequired_WhetherTheListIsNullOrEmpty()
        {
            var of = RuleSetFactory();

            var refusalOfNull = Assert.Throws<InvalidValueException>(() => of("and", null));
            var refusalOfEmpty = Assert.Throws<InvalidValueException>(() => of("and", []));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusalOfNull.Message, Is.EqualTo(NeedsACondition));
                Assert.That(refusalOfEmpty.Message, Is.EqualTo(NeedsACondition));
            }
        }

        [Test]
        public void ARuleSetWithTwoConditions_KeepsBothInTheOrderGiven_AndReadsAsTheCurrentSchemaVersion()
        {
            var state = Condition("state", "Doing");
            var type = Condition("type", "Bug");

            var ruleSet = RuleSetFactory()("and", [state, type]);

            var asStored = WorkItemRuleSetOf(ruleSet);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(asStored.Conditions.Select(c => (c.FieldKey, c.Operator, c.Value)),
                    Is.EqualTo(new[] { ("state", "equals", "Doing"), ("type", "equals", "Bug") }),
                    "The rule set must keep every condition it was given, in the order given, because the order is what the person typed.");
                Assert.That(asStored.Version, Is.EqualTo(1));
            }
        }

        [TestCase("or", "or")]
        [TestCase("OR", "or")]
        [TestCase("Or", "or")]
        [TestCase("and", "and")]
        [TestCase("AND", "and")]
        [TestCase(null, "and")]
        [TestCase("", "and")]
        [TestCase("xor", "and")]
        public void ARuleSetReadsItsModeAsOrOnlyWhenItIsOrInAnyLetterCase_AndAsAndForEverythingElse(string? typed, string read)
        {
            var ruleSet = RuleSetFactory()(typed, [Condition("state", "Doing")]);

            Assert.That(WorkItemRuleSetOf(ruleSet).Mode, Is.EqualTo(read));
        }

        [Test]
        public void ARuleSetCanOnlyBeMadeThroughItsRefusingFactory_ItHasNoPublicConstructorAndNoSecondPublicWay()
        {
            var type = RuleSetTypeOrFail();
            var publicConstructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
            var otherWays = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(method => method.ReturnType == type && method.Name != "Of")
                .Select(method => method.Name)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(publicConstructors, Is.Empty,
                    "DeliveryRuleSet has public constructors, so a rule set without a condition could be built without the refusal; make them private and build only through Of.");
                Assert.That(otherWays, Is.Empty,
                    "DeliveryRuleSet has a public way besides Of that returns a value (" + string.Join(", ", otherWays) + "); only Of may make one, because only Of refuses no conditions.");
            }
        }

        [Test]
        public void ADeliveryTakesItsRulesOnlyAsTheRuleSetValue_NoWayInTakesPlainRuleJsonText()
        {
            var ruleSetType = RuleSetTypeOrFail();
            var overloads = typeof(Delivery)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(method => method.Name == "SelectFeaturesByRule")
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(overloads.Any(method => method.GetParameters().Any(p => p.ParameterType == ruleSetType)), Is.True,
                    "Delivery.SelectFeaturesByRule does not take a DeliveryRuleSet; the Delivery must take its rules only as that value.");
                Assert.That(overloads.Any(method => method.GetParameters().Any(p => p.ParameterType == typeof(string))), Is.False,
                    "A Delivery.SelectFeaturesByRule overload takes plain text, so a rule-based Delivery without a condition can still be made in code; remove it.");
            }
        }

        [TestCase(null)]
        [TestCase("empty")]
        public async Task CreatingARuleBasedDeliveryWithNullOrNoRules_OnAPremiumLicense_AnswersBadRequestWithTheTextAtLeastOneRuleConditionIsRequired_AndAddsNothing(string? rules)
        {
            var answer = await Answer(() => CreateSubject().CreateDelivery(PortfolioId, RuleBased(RulesFor(rules))));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo(NeedsACondition));
                Assert.That(added, Is.Null, "A refused Delivery must not be added.");
                deliveryRepository.Verify(x => x.Save(), Times.Never);
            }
        }

        [TestCase(null)]
        [TestCase("empty")]
        public async Task UpdatingADeliveryToRuleBasedWithNullOrNoRules_OnAPremiumLicense_AnswersBadRequestWithTheTextAtLeastOneRuleConditionIsRequired_AndLeavesItChosenByHand(string? rules)
        {
            var existing = AHandPickedDelivery();

            var answer = await Answer(() => CreateSubject().UpdateDelivery(DeliveryId, RuleBased(RulesFor(rules))));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo(NeedsACondition));
                Assert.That(existing.SelectionMode, Is.EqualTo(DeliverySelectionMode.Manual));
                Assert.That(existing.RuleDefinitionJson, Is.Null);
                deliveryRepository.Verify(x => x.Save(), Times.Never);
            }
        }

        [Test]
        public async Task CreatingARuleBasedDeliveryWithNoRules_OnAFreeLicense_AnswersForbiddenAndNotBadRequest()
        {
            licenseService.Setup(x => x.CanUsePremiumFeatures()).Returns(false);

            var answer = await Answer(() => CreateSubject().CreateDelivery(PortfolioId, RuleBased(null)));

            AssertForbiddenWithThePremiumText(answer);
        }

        [Test]
        public async Task UpdatingADeliveryToRuleBasedWithNoRules_OnAFreeLicense_AnswersForbiddenAndNotBadRequest()
        {
            licenseService.Setup(x => x.CanUsePremiumFeatures()).Returns(false);
            AHandPickedDelivery();

            var answer = await Answer(() => CreateSubject().UpdateDelivery(DeliveryId, RuleBased(null)));

            AssertForbiddenWithThePremiumText(answer);
        }

        [Test]
        public async Task CreatingARuleBasedDeliveryWithNoRulesInAPortfolioThatDoesNotExist_AnswersBadRequestAndNotNotFound()
        {
            unitReader.Setup(x => x.FindUpperUnit(It.IsAny<int>())).Returns((Portfolio?)null);

            var answer = await Answer(() => CreateSubject().CreateDelivery(PortfolioId, RuleBased([])));

            Assert.That(answer, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo(NeedsACondition));
        }

        [Test]
        public async Task CreatingARuleBasedDeliveryWithNoNameAndNoRules_AnswersThatANameIsRequired()
        {
            var request = RuleBased(null);
            request.Name = string.Empty;

            var answer = await Answer(() => CreateSubject().CreateDelivery(PortfolioId, request));

            Assert.That(answer, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo(NeedsAName));
        }

        [Test]
        public async Task CreatingARuleBasedDeliveryDatedInThePastWithNoRules_AnswersThatTheDateMustBeInTheFuture()
        {
            var request = RuleBased(null);
            request.Date = TestToday.Clock.TodayAsUtcMidnight.AddDays(-1);

            var answer = await Answer(() => CreateSubject().CreateDelivery(PortfolioId, request));

            Assert.That(answer, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo(NeedsAFutureDate));
        }

        [Test]
        public async Task UpdatingADeliveryToRuleBasedWithNoNameAndNoRules_AnswersThatANameIsRequired()
        {
            AHandPickedDelivery();
            var request = RuleBased(null);
            request.Name = string.Empty;

            var answer = await Answer(() => CreateSubject().UpdateDelivery(DeliveryId, request));

            Assert.That(answer, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo(NeedsAName));
        }

        [Test]
        public async Task ReleasingAFollowingDeliveryToRulesWithNoRules_AnswersBadRequest_AndLeavesItFollowingItsReleaseWithTheSameVersion()
        {
            var versionAnOpenEditorHolds = Guid.NewGuid();
            var following = new Delivery("Release 1.0", TestToday.AFutureDate, PortfolioId)
            {
                Id = DeliveryId,
                ConcurrencyToken = versionAnOpenEditorHolds,
                SelectionMode = DeliverySelectionMode.SourceBound,
                SourceKey = "jira-release",
                SourceReference = "1.0",
            };
            deliveryRepository.Setup(x => x.GetByIdForUpdate(DeliveryId)).Returns(following);

            var answer = await Answer(() => CreateSubject().UpdateDelivery(DeliveryId, RuleBased(null)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo(NeedsACondition));
                Assert.That(following.SelectionMode, Is.EqualTo(DeliverySelectionMode.SourceBound));
                Assert.That(following.SourceReference, Is.EqualTo("1.0"));
                Assert.That(following.ConcurrencyToken, Is.EqualTo(versionAnOpenEditorHolds));
                deliveryRepository.Verify(x => x.Save(), Times.Never);
            }
        }

        [Test]
        public async Task CreatingARuleBasedDeliveryWithTwoConditionsAndModeOr_StoresTheRulesAsTheyAlwaysWereWrittenWithModeOr()
        {
            var request = RuleBased([Condition("state", "Doing"), Condition("type", "Bug")]);
            request.Mode = "OR";

            await Answer(() => CreateSubject().CreateDelivery(PortfolioId, request));

            var asBefore = WorkItemRuleSetJson.Serialize(new WorkItemRuleSet
            {
                Version = 1,
                Mode = "or",
                Conditions = [Condition("state", "Doing"), Condition("type", "Bug")],
            });
            Assert.That(added?.RuleDefinitionJson, Is.EqualTo(asBefore));
        }

        [Test]
        public async Task CreatingARuleBasedDeliveryWithOneConditionAndNoMode_StoresTheRulesAsTheyAlwaysWereWrittenWithModeAnd()
        {
            await Answer(() => CreateSubject().CreateDelivery(PortfolioId, RuleBased([Condition("state", "Doing")])));

            var asBefore = WorkItemRuleSetJson.Serialize(new WorkItemRuleSet
            {
                Version = 1,
                Mode = "and",
                Conditions = [Condition("state", "Doing")],
            });
            Assert.That(added?.RuleDefinitionJson, Is.EqualTo(asBefore));
        }

        [Test]
        public async Task ARuleBasedDeliveryStoredWithoutAnyCondition_IsStillListedWithNoRulesAndModeAnd()
        {
            var stored = new Delivery("Stored long ago", TestToday.AFutureDate, PortfolioId)
            {
                Id = DeliveryId,
                SelectionMode = DeliverySelectionMode.RuleBased,
                RuleDefinitionJson = "{\"Version\":1,\"Conditions\":[]}",
                RuleSchemaVersion = 1,
            };
            deliveryRepository.Setup(x => x.GetByUpperUnit(PortfolioId)).Returns([stored]);

            var answer = await CreateSubject().GetByUpperUnit(PortfolioId);

            var listed = ((PortfolioDeliveriesDto)((OkObjectResult)answer).Value!).Active.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed.Name, Is.EqualTo("Stored long ago"));
                Assert.That(listed.SelectionMode, Is.EqualTo(DeliverySelectionMode.RuleBased));
                Assert.That(listed.Rules, Is.Empty);
                Assert.That(listed.Mode, Is.EqualTo("and"));
            }
        }

        private static WorkItemRuleCondition Condition(string fieldKey, string value)
            => new() { FieldKey = fieldKey, Operator = "equals", Value = value };

        private static List<WorkItemRuleCondition>? RulesFor(string? rules) => rules == null ? null : new List<WorkItemRuleCondition>();

        private static UpdateDeliveryRequest RuleBased(List<WorkItemRuleCondition>? rules) => new()
        {
            Name = "Rules decide",
            Date = TestToday.AFutureDate,
            FeatureIds = [],
            SelectionMode = DeliverySelectionMode.RuleBased,
            Rules = rules,
        };

        private Delivery AHandPickedDelivery()
        {
            var existing = new Delivery("Picked by hand", TestToday.AFutureDate, PortfolioId) { Id = DeliveryId };
            deliveryRepository.Setup(x => x.GetByIdForUpdate(DeliveryId)).Returns(existing);
            return existing;
        }

        private static void AssertForbiddenWithThePremiumText(IActionResult answer)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<ObjectResult>().With.Property(nameof(ObjectResult.StatusCode)).EqualTo(StatusCodes.Status403Forbidden),
                    "A free license must be told about the license, not about the missing rules, because the license check comes first.");
                Assert.That(((ObjectResult)answer).Value, Is.EqualTo(NeedsPremium));
            }
        }

        /// <summary>
        /// What the caller of the action is answered: the returned result, or the result the registered
        /// filter makes of a refusal the action throws.
        /// </summary>
        private static async Task<IActionResult> Answer(Func<Task<IActionResult>> call)
        {
            try
            {
                return await call();
            }
            catch (Exception thrown)
            {
                var context = new ExceptionContext(
                    new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()),
                    [])
                {
                    Exception = thrown,
                };
                new InvalidValueExceptionFilter().OnException(context);

                if (context.Result is null)
                {
                    ExceptionDispatchInfo.Capture(thrown).Throw();
                }

                return context.Result;
            }
        }

        private DeliveriesController CreateSubject()
        {
            return new DeliveriesController(
                deliveryRepository.Object,
                unitReader.Object,
                licenseService.Object,
                deliveryRuleService.Object,
                rbacAdministrationService.Object,
                metricSnapshots.Object,
                new DeliveryMetricValuesProjector(blackoutPeriods.Object),
                TestToday.Clock,
                Mock.Of<IDeliverySourceResolver>(),
                ContentsOfADelivery.ReadFrom(() => []),
                new FeaturesHeldByTheUpperUnits(_ => []).AsTrackedRepository(),
                Mock.Of<IConnectionReader>(),
                Mock.Of<IOrganisationStructureQuery>(),
                OpenToTheReader.EveryUnitOf(unitReader.Object));
        }

        // The value does not exist yet, so it is reached by name: a missing type or member fails as an
        // assertion that says what is missing, not as a build error.
        private static Type RuleSetTypeOrFail()
        {
            var type = typeof(Delivery).Assembly.GetType("Lighthouse.Backend.Models.DeliveryRuleSet");
            if (type is null)
            {
                Assert.Fail("Lighthouse.Backend.Models.DeliveryRuleSet does not exist; the rule of at least one condition must live in this value.");
            }

            return type!;
        }

        private static Func<string?, IEnumerable<WorkItemRuleCondition>?, object> RuleSetFactory()
        {
            var of = RuleSetTypeOrFail().GetMethod(
                "Of", BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(IEnumerable<WorkItemRuleCondition>)]);
            if (of is null)
            {
                Assert.Fail("DeliveryRuleSet.Of(string?, IEnumerable<WorkItemRuleCondition>) does not exist; it must refuse no conditions with an InvalidValueException.");
            }

            return (mode, conditions) =>
            {
                try
                {
                    return of.Invoke(null, [mode, conditions])!;
                }
                catch (TargetInvocationException wrapped) when (wrapped.InnerException is not null)
                {
                    ExceptionDispatchInfo.Capture(wrapped.InnerException).Throw();
                    throw;
                }
            };
        }

        private static WorkItemRuleSet WorkItemRuleSetOf(object ruleSet)
        {
            var toWorkItemRuleSet = RuleSetTypeOrFail().GetMethod("ToWorkItemRuleSet", BindingFlags.Public | BindingFlags.Instance, Type.EmptyTypes);
            if (toWorkItemRuleSet is null)
            {
                Assert.Fail("DeliveryRuleSet.ToWorkItemRuleSet() does not exist; the rule set must hand its mode, version and conditions on as a WorkItemRuleSet.");
            }

            return (WorkItemRuleSet)toWorkItemRuleSet.Invoke(ruleSet, null)!;
        }
    }
}
