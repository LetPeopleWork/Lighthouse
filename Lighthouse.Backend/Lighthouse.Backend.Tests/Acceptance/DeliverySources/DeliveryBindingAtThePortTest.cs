using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.DeliverySources;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.DeliverySources
{
    /// <summary>
    /// A person makes a Delivery that follows a Release of the tracker, tries to change what the Release owns, and
    /// takes the Delivery back by hand. The route that edits a Delivery reads its mode and applies its payload in one
    /// order, so a bound Delivery refuses every hand write while stopping to follow the Release - itself a hand write
    /// - still goes through. Scenarios drive the Deliveries route over the in-process harness with no web host; the
    /// tracker is the only double and offers one Release that tags one of the unit's two items.
    /// </summary>
    [TestFixture]
    public class DeliveryBindingAtThePortTest
    {
        private const string ReleaseSource = "jira-release";

        private const string TheRelease = "10007";

        private const string TheReleaseName = "Release 3.0";

        private const string TheTaggedItem = "LGH-1";

        private const string TheUntaggedItem = "LGH-2";

        private const string ANameSomebodyTyped = "Renamed By Hand";

        private static readonly DateTime TheReleaseDate = new(2027, 3, 18, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime ADateSomebodyPicked = new(2027, 9, 30, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime AReleaseDateThatHasAlreadyPassed = new(2024, 2, 6, 0, 0, 0, DateTimeKind.Utc);

        private static readonly List<WorkItemRuleCondition> ARuleSomebodyWrote =
        [
            new WorkItemRuleCondition { FieldKey = "type", Operator = "equals", Value = "Epic" },
        ];

        /// <summary>
        /// The four edits that leave the Delivery following the Release. Each names one write the aggregate refuses
        /// while bound, so a route that stopped discarding the payload shows up as the Delivery wearing the typed value.
        /// </summary>
        private static readonly TestCaseData[] EveryHandEditToWhatTheReleaseOwns =
        [
            new TestCaseData(HandEdit.Rename).SetName("{m}(a name somebody typed)"),
            new TestCaseData(HandEdit.Reschedule).SetName("{m}(a date somebody picked)"),
            new TestCaseData(HandEdit.ReplaceTheFeatures).SetName("{m}(a Feature list somebody assembled)"),
            new TestCaseData(HandEdit.SelectFeaturesByRule).SetName("{m}(a rule somebody wrote)"),
        ];

        public enum HandEdit
        {
            Rename,
            Reschedule,
            ReplaceTheFeatures,
            SelectFeaturesByRule,
        }

        private readonly Mock<ILicenseService> licence = new();

        private ServicePortHarness harness = null!;

        private DateTime theReleaseIsDated;

        private int theUnit;

        [SetUp]
        public async Task GiveTheScenarioItsOwnInstallation()
        {
            licence.Reset();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
            theReleaseIsDated = TheReleaseDate;

            harness = new ServicePortHarness(RegisterWhatTheDeliveriesUse);
            theUnit = await GivenAUnitWhoseReleaseTagsOneOfItsTwoItems();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task A_Delivery_made_from_a_Release_says_what_the_Release_says_and_gets_it_all_back_when_taken_back_by_hand()
        {
            await WhenTheDeliveryIsCreatedFromTheRelease();
            var bound = TheOnlyDelivery();

            var handEdit = await WhenTheDeliveryIsEditedByHandWhileStillFollowingTheRelease(bound.Id, HandEdit.Rename);
            var afterTheHandEdit = TheOnlyDelivery();

            var takenBack = await WhenTheDeliveryIsTakenBackByHand(bound.Id, ADateSomebodyPicked);
            var afterBeingTakenBack = TheOnlyDelivery();

            Assert.That(handEdit, Is.InstanceOf<OkResult>(), "WHAT: the hand edit of a bound Delivery was not answered ok. WHY: the payload is read and discarded, not refused. HOW: answer ok and keep the Release's values.");
            ThenTheDeliverySaysWhatTheReleaseSays(bound, TheReleaseDate);
            ThenTheDeliverySaysWhatTheReleaseSays(afterTheHandEdit, TheReleaseDate);
            Assert.That(takenBack, Is.InstanceOf<OkResult>(), "WHAT: taking the Delivery back by hand was not answered ok. WHY: stopping to follow a Release is itself a hand write the route must let through. HOW: read the mode before the payload is applied.");
            ThenTheDeliveryIsItsOwnAgainCarryingWhatTheReleaseLeft(afterBeingTakenBack, TheReleaseDate);
        }

        [TestCaseSource(nameof(EveryHandEditToWhatTheReleaseOwns))]
        public async Task A_Delivery_that_follows_a_Release_wears_none_of_what_a_payload_asks_of_it(HandEdit edit)
        {
            await WhenTheDeliveryIsCreatedFromTheRelease();
            var bound = TheOnlyDelivery();

            var handEdit = await WhenTheDeliveryIsEditedByHandWhileStillFollowingTheRelease(bound.Id, edit);
            var afterTheHandEdit = TheOnlyDelivery();

            Assert.That(handEdit, Is.InstanceOf<OkResult>(), $"WHAT: the hand edit {edit} of a bound Delivery was answered {handEdit}. WHY: the payload is read and discarded. HOW: answer ok and keep the Release's values.");
            ThenTheDeliverySaysWhatTheReleaseSays(afterTheHandEdit, TheReleaseDate);
        }

        /// <summary>
        /// A Release that has come and gone is when somebody stops following it, so a future-date check on this path
        /// would make the past-dated ones the only Deliveries nobody could ever take back.
        /// </summary>
        [Test]
        public async Task A_Delivery_following_a_Release_that_has_already_shipped_can_still_be_taken_back_by_hand()
        {
            theReleaseIsDated = AReleaseDateThatHasAlreadyPassed;
            await WhenTheDeliveryIsCreatedFromTheRelease();
            var bound = TheOnlyDelivery();

            var takenBack = await WhenTheDeliveryIsTakenBackByHand(bound.Id, AReleaseDateThatHasAlreadyPassed);
            var afterBeingTakenBack = TheOnlyDelivery();

            Assert.That(takenBack, Is.InstanceOf<OkResult>(), "WHAT: taking back a Delivery of a Release that shipped long ago was refused. WHY: the date on screen is the Release's, past or not. HOW: check no date when a Delivery stops following its Release.");
            ThenTheDeliveryIsItsOwnAgainCarryingWhatTheReleaseLeft(afterBeingTakenBack, AReleaseDateThatHasAlreadyPassed);
        }

        /// <summary>
        /// A licence that lapses must not strand a Delivery mid-binding: pointing it at the Release again is refused,
        /// and taking it back by hand stays open, so the way out is never closed.
        /// </summary>
        [Test]
        public async Task A_lapsed_licence_refuses_to_follow_a_Release_and_still_lets_the_Delivery_be_taken_back()
        {
            await WhenTheDeliveryIsCreatedFromTheRelease();
            var bound = TheOnlyDelivery();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(false);

            var refusedUpdate = await WhenTheDeliveryIsPointedAtTheReleaseAgain(bound.Id);
            var afterTheRefusal = TheOnlyDelivery();
            var takenBack = await WhenTheDeliveryIsTakenBackByHand(bound.Id, ADateSomebodyPicked);
            var afterBeingTakenBack = TheOnlyDelivery();

            Assert.That((refusedUpdate as ObjectResult)?.StatusCode, Is.EqualTo(StatusCodes403), $"WHAT: following the Release again without a licence was answered {refusedUpdate}. WHY: following a Release is premium. HOW: refuse with 403.");
            ThenTheDeliverySaysWhatTheReleaseSays(afterTheRefusal, TheReleaseDate);
            Assert.That(takenBack, Is.InstanceOf<OkResult>(), "WHAT: taking the Delivery back without a licence was refused. WHY: the way out of a Release is never closed. HOW: let a take-back through whatever the licence.");
            ThenTheDeliveryIsItsOwnAgainCarryingWhatTheReleaseLeft(afterBeingTakenBack, TheReleaseDate);
        }

        // --- Given ---

        private const int StatusCodes403 = 403;

        private void RegisterWhatTheDeliveriesUse(IServiceCollection services)
        {
            UnitServicesAsTheProductBuildsThem.Register(services, [], new QueueThatRunsAtOnce(), new UnitEventsSeen(), new ForecastsAskedFor());
            services.AddForecasting();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, new DateOnly(2026, 12, 1));
            services.AddPromises();
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped(_ => Mock.Of<IBlockedItemService>());
            services.AddScoped(_ => licence.Object);
            services.AddScoped(_ => TheRights());
            services.AddScoped(_ => TheConnectors());
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(2026, 10, 2, 9, 0, 0, TimeSpan.Zero)));
        }

        private static IRbacAdministrationService TheRights()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.CanSatisfyRequirementAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<RbacGuardRequirement>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            return rights.Object;
        }

        // The tracker is the only thing doubled: it offers the Jira Release source and answers the Release with the item it tags now.
        private IWorkTrackingConnectorFactory TheConnectors()
        {
            var connector = new Mock<IWorkTrackingConnector>();
            var releases = connector.As<IDeliverySourceProvider>();
            releases.Setup(provider => provider.AvailableSources(It.IsAny<WorkTrackingSystemConnection>()))
                .Returns([new DeliverySourceDescriptor(ReleaseSource, "Jira releases")]);
            releases.Setup(provider => provider.ResolveMany(It.IsAny<WorkTrackingSystemConnection>(), ReleaseSource, It.IsAny<IReadOnlyList<string>>(), It.IsAny<DeliverySourceSweepPurpose>()))
                .ReturnsAsync((WorkTrackingSystemConnection _, string _, IReadOnlyList<string> references, DeliverySourceSweepPurpose _) =>
                    (IReadOnlyDictionary<string, DeliverySourceResolution>)references.ToDictionary(
                        reference => reference,
                        reference => (DeliverySourceResolution)new DeliverySourceResolution.Resolved(new DeliverySourceSnapshot(TheReleaseName, theReleaseIsDated, [TheTaggedItem]))));

            var factory = new Mock<IWorkTrackingConnectorFactory>();
            factory.Setup(connectors => connectors.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(connector.Object);
            return factory.Object;
        }

        private async Task<int> GivenAUnitWhoseReleaseTagsOneOfItsTwoItems()
        {
            using (var installing = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(installing.ServiceProvider, new DateOnly(2026, 12, 1));
            }

            using var scope = harness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var unit = context.Portfolios.Single(candidate => candidate.Name == "Checkout");
            context.Features.AddRange(AnItem(TheTaggedItem, "Ship the thing", unit), AnItem(TheUntaggedItem, "Ship the other thing", unit));
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);

            return unit.Id;
        }

        // --- When ---

        private async Task<IActionResult> WhenTheDeliveryIsCreatedFromTheRelease()
        {
            using var scope = harness.NewScope();
            var answer = await TheDeliveryRoutes(scope.ServiceProvider).CreateDelivery(theUnit, ARequestToFollowTheRelease());
            Assert.That(answer, Is.InstanceOf<OkResult>(), $"WHAT: making a Delivery from the Release was answered {answer} ({(answer as ObjectResult)?.Value}). WHY: a licensed person follows a Release of their unit's connection. HOW: bind the Delivery to the Release.");
            return answer;
        }

        private async Task<IActionResult> WhenTheDeliveryIsEditedByHandWhileStillFollowingTheRelease(int deliveryId, HandEdit edit)
        {
            var request = ARequestToFollowTheRelease();

            switch (edit)
            {
                case HandEdit.Rename:
                    request.Name = ANameSomebodyTyped;
                    break;
                case HandEdit.Reschedule:
                    request.Date = ADateSomebodyPicked;
                    break;
                case HandEdit.ReplaceTheFeatures:
                    request.FeatureIds = [TheIdOf(TheUntaggedItem)];
                    break;
                default:
                    request.Rules = ARuleSomebodyWrote;
                    request.Mode = WorkItemRuleSet.ModeOr;
                    break;
            }

            return await Put(deliveryId, request);
        }

        /// <summary>
        /// One request carrying both halves of the tension: it asks to choose the Features by hand, the fifth write a
        /// bound Delivery refuses, and it asks to stop following the Release, which must go through.
        /// </summary>
        private Task<IActionResult> WhenTheDeliveryIsTakenBackByHand(int deliveryId, DateTime dateInThePayload)
            => Put(deliveryId, new UpdateDeliveryRequest
            {
                Name = ANameSomebodyTyped,
                Date = dateInThePayload,
                FeatureIds = [TheIdOf(TheUntaggedItem)],
                SelectionMode = DeliverySelectionMode.Manual,
            });

        private Task<IActionResult> WhenTheDeliveryIsPointedAtTheReleaseAgain(int deliveryId) => Put(deliveryId, ARequestToFollowTheRelease());

        private async Task<IActionResult> Put(int deliveryId, UpdateDeliveryRequest request)
        {
            using var scope = harness.NewScope();
            return await TheDeliveryRoutes(scope.ServiceProvider).UpdateDelivery(deliveryId, request);
        }

        private static UpdateDeliveryRequest ARequestToFollowTheRelease()
            => new()
            {
                Name = TheReleaseName,
                Date = TheReleaseDate,
                FeatureIds = [],
                SelectionMode = DeliverySelectionMode.SourceBound,
                SourceKey = ReleaseSource,
                SourceReference = TheRelease,
            };

        // --- Then ---

        private Held TheOnlyDelivery()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var delivery = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>().GetByUpperUnit(theUnit).Single();
            var items = context.Features.Where(feature => delivery.FeatureIds.Contains(feature.Id)).Select(feature => feature.ReferenceId).ToList();

            return new Held(delivery.Id, delivery.Name, delivery.Date, delivery.SelectionMode, delivery.SourceKey, delivery.SourceReference, items);
        }

        private int TheIdOf(string item)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features.Single(feature => feature.ReferenceId == item).Id;
        }

        private static void ThenTheDeliverySaysWhatTheReleaseSays(Held delivery, DateTime expectedDate)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.SourceBound));
                Assert.That(delivery.SourceKey, Is.EqualTo(ReleaseSource));
                Assert.That(delivery.SourceReference, Is.EqualTo(TheRelease));
                Assert.That(delivery.Name, Is.EqualTo(TheReleaseName));
                Assert.That(delivery.Date, Is.EqualTo(expectedDate));
                Assert.That(delivery.Items, Is.EqualTo(new[] { TheTaggedItem }), "WHAT: the bound Delivery holds other items than the one the Release tags. WHY: the Release alone says what a bound Delivery holds. HOW: ignore the Feature list of the payload.");
            }
        }

        private static void ThenTheDeliveryIsItsOwnAgainCarryingWhatTheReleaseLeft(Held delivery, DateTime expectedDate)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.Manual));
                Assert.That(delivery.SourceKey, Is.Null);
                Assert.That(delivery.SourceReference, Is.Null);
                Assert.That(delivery.Name, Is.EqualTo(TheReleaseName), "the last synced name is why somebody releases a Delivery rather than deleting it.");
                Assert.That(delivery.Date, Is.EqualTo(expectedDate));
                Assert.That(delivery.Items, Is.EqualTo(new[] { TheTaggedItem }), "WHAT: the released Delivery holds other items than the Release last gave it. WHY: taking back keeps what the Release left. HOW: ignore the payload's Features when a Delivery is released.");
            }
        }

        // --- The routes as the product builds them ---

        private static DeliveriesController TheDeliveryRoutes(IServiceProvider services)
        {
            var constructor = typeof(DeliveriesController).GetConstructors().Single();
            var arguments = constructor.GetParameters()
                .Select(parameter => WhatTheContainerBuilds(services, parameter.ParameterType) ?? ADoubleOf(parameter.ParameterType))
                .ToArray();

            return (DeliveriesController)constructor.Invoke(arguments);
        }

        private static object? WhatTheContainerBuilds(IServiceProvider services, Type type)
        {
            try
            {
                return services.GetService(type);
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        private static object ADoubleOf(Type type) => ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!).Object;

        private static Feature AnItem(string reference, string name, Portfolio unit)
        {
            var item = new Feature(new WorkItemBase
            {
                ReferenceId = reference,
                Name = name,
                Type = "Epic",
                ParentReferenceId = string.Empty,
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                Order = reference,
            }, []);
            item.UpperUnits.Add(unit);
            return item;
        }

        private sealed record Held(int Id, string Name, DateTime Date, DeliverySelectionMode SelectionMode, string? SourceKey, string? SourceReference, List<string> Items);
    }
}
