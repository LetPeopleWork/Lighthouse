using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.DTO.Archived;
using Lighthouse.Backend.API.Filters;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class DeliverySourceRefusalTest
    {
        private const int PortfolioId = 3;
        private const int DeliveryId = 42;
        private const string JiraRelease = "jira-release";
        private const string AutumnRelease = "10412";
        private const string WinterRelease = "10999";
        private const string MustNameItsSource = "A source-bound delivery must name the source it follows";

        private Mock<IDeliveryRepository> deliveryRepository;
        private Mock<ILicenseService> licenseService;
        private Mock<IRbacAdministrationService> rbacAdministrationService;
        private Mock<IDeliverySourceResolver> deliverySourceResolver;
        private Delivery? added;

        [SetUp]
        public void Setup()
        {
            added = null;
            deliveryRepository = new Mock<IDeliveryRepository>();
            deliveryRepository.Setup(x => x.Add(It.IsAny<Delivery>())).Callback<Delivery>(delivery => added = delivery);
            licenseService = new Mock<ILicenseService>();
            licenseService.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            rbacAdministrationService = new Mock<IRbacAdministrationService>();
            TheCallerMayChangeThePortfolio(true);
            deliverySourceResolver = new Mock<IDeliverySourceResolver>();
            TheConnectionOffersEverySource(true);
        }

        [TestCase(null, AutumnRelease)]
        [TestCase("", AutumnRelease)]
        [TestCase(JiraRelease, null)]
        [TestCase(JiraRelease, "")]
        [TestCase(null, "")]
        public void ASourceWithAMissingOrEmptyKeyOrReference_IsRefusedWithTheTextASourceBoundDeliveryMustNameTheSourceItFollows(
            string? key, string? reference)
        {
            var named = SourceFactory();

            var refusal = Assert.Throws<InvalidValueException>(() => named(key, reference));

            Assert.That(refusal.Message, Is.EqualTo(MustNameItsSource));
        }

        [Test]
        public void ASourceWhoseKeyAndReferenceAreOnlySpaces_IsTaken_AndTheDeliveryFollowsItWithThoseSpacesKept()
        {
            var named = SourceFactory();
            var bindToSource = BindToSourceTakingTheValueOrFail();
            var delivery = new Delivery("Autumn", TestToday.AFutureDate, PortfolioId);

            bindToSource.Invoke(delivery, [named(" ", "  ")]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.SourceBound));
                Assert.That(delivery.SourceKey, Is.EqualTo(" "));
                Assert.That(delivery.SourceReference, Is.EqualTo("  "));
            }
        }

        [Test]
        public void ASourceCanOnlyBeMadeThroughItsRefusingFactory_ItHasNoPublicConstructorAndNoOtherPublicWay()
        {
            var type = SourceTypeOrFail();
            var namedByKeyAndReference = NamedOrFail();
            var otherFactories = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(method => method.ReturnType == type && method != namedByKeyAndReference)
                .Select(method => method.Name);
            var changeableProperties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.SetMethod is { IsPublic: true })
                .Select(property => property.Name);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(type.IsClass, Is.True,
                    "DeliverySource is a struct, so its default value is a source without a key that nothing refused; make it a class.");
                Assert.That(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance), Is.Empty,
                    "DeliverySource has public constructors, so a source without a key could be built without the refusal; make them private and build only through Named.");
                Assert.That(otherFactories, Is.Empty,
                    "DeliverySource can be made in a public way besides Named(key, reference); only that one may make a source, because only it refuses.");
                Assert.That(changeableProperties, Is.Empty,
                    "DeliverySource has properties that can be set from outside, so a source can lose its key after it was accepted; make them read-only.");
            }
        }

        [Test]
        public void ADeliveryIsBoundOnlyByTheSourceValue_NoPublicWayTakesAPlainKeyAndReference()
        {
            BindToSourceTakingTheValueOrFail();

            var waysTakingPlainTexts = typeof(Delivery)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(method => method.GetParameters().Count(parameter => parameter.ParameterType == typeof(string)) > 1)
                .Select(method => method.Name);

            Assert.That(waysTakingPlainTexts, Is.Empty,
                "A Delivery still takes a source as plain texts, so one that follows a source without a name can still be made in code; take a DeliverySource instead.");
        }

        [TestCase(null, AutumnRelease)]
        [TestCase(JiraRelease, "")]
        public async Task CreatingASourceBoundDeliveryWithoutKeyOrReference_AnswersBadRequestWithTheTextItMustNameItsSource_AsksForNoSource_AndStoresNothing(
            string? key, string? reference)
        {
            var answer = await Answer(() => CreateSubject().CreateDelivery(PortfolioId, SourceBound(key, reference)));

            using (Assert.EnterMultipleScope())
            {
                AssertItMustNameItsSource(answer);
                AssertNoSourceWasAskedFor();
                Assert.That(added, Is.Null, "A refused Delivery must not be added.");
                deliveryRepository.Verify(x => x.Save(), Times.Never);
            }
        }

        [Test]
        public async Task CreatingASourceBoundDeliveryWithoutKey_OnAFreeLicense_AnswersBadRequestAndNotForbidden()
        {
            licenseService.Setup(x => x.CanUsePremiumFeatures()).Returns(false);

            var answer = await Answer(() => CreateSubject().CreateDelivery(PortfolioId, SourceBound(null, AutumnRelease)));

            AssertItMustNameItsSource(answer);
        }

        [Test]
        public async Task CreatingASourceBoundDeliveryWithoutReference_WithNoNameAndAPastDate_AnswersThatItMustNameItsSource()
        {
            var request = SourceBound(JiraRelease, null);
            request.Name = string.Empty;
            request.Date = TestToday.Clock.TodayAsUtcMidnight.AddDays(-1);

            var answer = await Answer(() => CreateSubject().CreateDelivery(PortfolioId, request));

            AssertItMustNameItsSource(answer);
        }

        [Test]
        public async Task CreatingASourceBoundDeliveryWhoseKeyIsOnlyASpace_IsNotRefusedForIt_ButAnswersNotFoundBecauseThePortfolioOffersNoSuchSource()
        {
            TheConnectionOffersEverySource(false);

            var answer = await Answer(() => CreateSubject().CreateDelivery(PortfolioId, SourceBound(" ", " ")));

            Assert.That(answer, Is.InstanceOf<NotFoundObjectResult>().With.Property(nameof(NotFoundObjectResult.Value))
                .EqualTo("Unit with ID 3 offers no delivery source called ' '"));
        }

        [Test]
        public async Task UpdatingAHandPickedDeliveryToSourceBoundWithoutKey_OnAPremiumLicense_AnswersBadRequestWithTheTextItMustNameItsSource_AsksForNoSource_AndLeavesItHandPickedWithTheSameVersion()
        {
            var existing = AStoredDelivery(DeliverySelectionMode.Manual, null, null);
            var versionAnOpenEditorHolds = existing.ConcurrencyToken;

            var answer = await Answer(() => CreateSubject().UpdateDelivery(DeliveryId, SourceBound("", AutumnRelease)));

            using (Assert.EnterMultipleScope())
            {
                AssertItMustNameItsSource(answer);
                AssertNoSourceWasAskedFor();
                Assert.That(existing.SelectionMode, Is.EqualTo(DeliverySelectionMode.Manual));
                Assert.That(existing.ConcurrencyToken, Is.EqualTo(versionAnOpenEditorHolds));
                deliveryRepository.Verify(x => x.Save(), Times.Never);
            }
        }

        [TestCase(null, AutumnRelease)]
        [TestCase(JiraRelease, "")]
        public async Task UpdatingADeliveryThatAlreadyFollowsAnotherSourceWithoutKeyOrReference_AnswersBadRequest_AndLeavesItFollowingThatSourceWithTheSameVersion(
            string? key, string? reference)
        {
            var following = AStoredDelivery(DeliverySelectionMode.SourceBound, JiraRelease, WinterRelease);
            var versionAnOpenEditorHolds = following.ConcurrencyToken;

            var answer = await Answer(() => CreateSubject().UpdateDelivery(DeliveryId, SourceBound(key, reference)));

            using (Assert.EnterMultipleScope())
            {
                AssertItMustNameItsSource(answer);
                Assert.That(following.SelectionMode, Is.EqualTo(DeliverySelectionMode.SourceBound));
                Assert.That(following.SourceKey, Is.EqualTo(JiraRelease));
                Assert.That(following.SourceReference, Is.EqualTo(WinterRelease));
                Assert.That(following.ConcurrencyToken, Is.EqualTo(versionAnOpenEditorHolds));
                deliveryRepository.Verify(x => x.Save(), Times.Never);
            }
        }

        [Test]
        public async Task UpdatingADeliveryToSourceBoundWithoutReference_OnAFreeLicense_AnswersBadRequestAndNotForbidden()
        {
            licenseService.Setup(x => x.CanUsePremiumFeatures()).Returns(false);
            AStoredDelivery(DeliverySelectionMode.Manual, null, null);

            var answer = await Answer(() => CreateSubject().UpdateDelivery(DeliveryId, SourceBound(JiraRelease, null)));

            AssertItMustNameItsSource(answer);
        }

        [Test]
        public async Task UpdatingADeliveryThatDoesNotExistToSourceBoundWithoutKeyAndReference_AnswersNotFoundAndNotBadRequest()
        {
            var answer = await Answer(() => CreateSubject().UpdateDelivery(DeliveryId, SourceBound("", "")));

            Assert.That(answer, Is.InstanceOf<NotFoundObjectResult>());
        }

        [Test]
        public async Task UpdatingADeliveryToSourceBoundWithoutKeyAndReference_WithoutTheRightToChangeThePortfolio_AnswersForbiddenAndNotBadRequest()
        {
            AStoredDelivery(DeliverySelectionMode.Manual, null, null);
            TheCallerMayChangeThePortfolio(false);

            var answer = await Answer(() => CreateSubject().UpdateDelivery(DeliveryId, SourceBound("", "")));

            Assert.That(answer, Is.InstanceOf<ForbidResult>());
        }

        [Test]
        public async Task ReleasingADeliveryFromItsSourceToHandPickedWithEmptySourceFields_AnswersOk_AndItFollowsNothing()
        {
            var following = AStoredDelivery(DeliverySelectionMode.SourceBound, JiraRelease, WinterRelease);
            var request = SourceBound("", "");
            request.SelectionMode = DeliverySelectionMode.Manual;

            var answer = await Answer(() => CreateSubject().UpdateDelivery(DeliveryId, request));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<OkResult>());
                Assert.That(following.SelectionMode, Is.EqualTo(DeliverySelectionMode.Manual));
                Assert.That(following.SourceKey, Is.Null);
            }
        }

        [Test]
        public async Task ASourceBoundDeliveryStoredWithAnEmptyKey_StillLoadsAndIsListedWithItsEmptyKey()
        {
            var stored = AStoredDelivery(DeliverySelectionMode.SourceBound, string.Empty, AutumnRelease);
            deliveryRepository.Setup(x => x.GetByUpperUnit(PortfolioId)).Returns([stored]);

            var answer = await CreateSubject().GetByUpperUnit(PortfolioId);

            var listed = ((PortfolioDeliveriesDto)((OkObjectResult)answer).Value!).Active.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed.Id, Is.EqualTo(DeliveryId));
                Assert.That(listed.SelectionMode, Is.EqualTo(DeliverySelectionMode.SourceBound));
                Assert.That(listed.SourceKey, Is.Empty);
            }
        }

        private static UpdateDeliveryRequest SourceBound(string? key, string? reference) => new()
        {
            Name = "The release decides",
            Date = TestToday.AFutureDate,
            FeatureIds = [],
            SelectionMode = DeliverySelectionMode.SourceBound,
            SourceKey = key,
            SourceReference = reference,
        };

        private Delivery AStoredDelivery(DeliverySelectionMode selectionMode, string? key, string? reference)
        {
            var stored = new Delivery("Stored", TestToday.AFutureDate, PortfolioId)
            {
                Id = DeliveryId,
                ConcurrencyToken = Guid.NewGuid(),
                SelectionMode = selectionMode,
                SourceKey = key,
                SourceReference = reference,
            };
            deliveryRepository.Setup(x => x.GetByIdForUpdate(DeliveryId)).Returns(stored);
            return stored;
        }

        private void TheCallerMayChangeThePortfolio(bool allowed)
        {
            rbacAdministrationService
                .Setup(x => x.CanSatisfyRequirementAsync(
                    It.IsAny<ClaimsPrincipal>(),
                    It.IsAny<RbacGuardRequirement>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(allowed);
        }

        private void TheConnectionOffersEverySource(bool offered)
        {
            deliverySourceResolver
                .Setup(x => x.OffersSource(It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<string>()))
                .Returns(offered);
        }

        private static void AssertItMustNameItsSource(IActionResult answer)
        {
            Assert.That(answer, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo(MustNameItsSource),
                "A source-bound Delivery that names no source must be answered with that, before anything else that is wrong with it.");
        }

        private void AssertNoSourceWasAskedFor()
        {
            Assert.That(deliverySourceResolver.Invocations, Is.Empty,
                "A Delivery that names no source was looked up anyway; it must be refused before any source is asked about.");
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
            var unitReader = new Mock<IUnitReader>();
            unitReader.Setup(x => x.FindUpperUnit(PortfolioId)).Returns(new Portfolio { Id = PortfolioId, Name = "Lighthouse" });
            unitReader.Setup(x => x.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns(UnitNames.None);
            var connections = new Mock<IConnectionReader>();
            connections.Setup(x => x.Find(It.IsAny<int>())).Returns(new WorkTrackingSystemConnection());
            var metricSnapshots = new Mock<IDeliveryMetricSnapshotRepository>();
            metricSnapshots.Setup(x => x.GetSnapshotCountsByDelivery(It.IsAny<IEnumerable<int>>())).Returns(new Dictionary<int, int>());
            var blackoutPeriods = new Mock<IBlackoutPeriodService>();
            blackoutPeriods
                .Setup(x => x.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(new List<BlackoutPeriod>());

            return new DeliveriesController(
                deliveryRepository.Object,
                unitReader.Object,
                licenseService.Object,
                Mock.Of<IDeliveryRuleService>(),
                rbacAdministrationService.Object,
                metricSnapshots.Object,
                new DeliveryMetricValuesProjector(blackoutPeriods.Object),
                TestToday.Clock,
                deliverySourceResolver.Object,
                ContentsOfADelivery.ReadFrom(() => []),
                new FeaturesHeldByTheUpperUnits(_ => []).AsTrackedRepository(),
                connections.Object,
                Mock.Of<IOrganisationStructureQuery>(),
                OpenToTheReader.EveryUnitOf(unitReader.Object));
        }

        // The value does not exist yet, so it is reached by name: a missing type or member fails as an
        // assertion that says what is missing, not as a build error.
        private static Type SourceTypeOrFail()
        {
            var type = typeof(Delivery).Assembly.GetType("Lighthouse.Backend.Models.DeliverySource");
            if (type is null)
            {
                Assert.Fail("Lighthouse.Backend.Models.DeliverySource does not exist; the rule that a source-bound Delivery names its source must live in this value.");
            }

            return type!;
        }

        private static MethodInfo NamedOrFail()
        {
            var named = SourceTypeOrFail().GetMethod("Named", BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(string)]);
            if (named is null)
            {
                Assert.Fail("DeliverySource.Named(string? key, string? reference) does not exist; it must refuse a missing key or reference with an InvalidValueException.");
            }

            return named!;
        }

        private static MethodInfo BindToSourceTakingTheValueOrFail()
        {
            var bindToSource = typeof(Delivery).GetMethod(
                "BindToSource", BindingFlags.Public | BindingFlags.Instance, [SourceTypeOrFail()]);
            if (bindToSource is null)
            {
                Assert.Fail("Delivery.BindToSource(DeliverySource) does not exist; a Delivery must take the source it follows as that value.");
            }

            return bindToSource!;
        }

        private static Func<string?, string?, object> SourceFactory()
        {
            var named = NamedOrFail();

            return (key, reference) =>
            {
                try
                {
                    return named.Invoke(null, [key, reference])!;
                }
                catch (TargetInvocationException wrapped) when (wrapped.InnerException is not null)
                {
                    ExceptionDispatchInfo.Capture(wrapped.InnerException).Throw();
                    throw;
                }
            };
        }
    }
}
