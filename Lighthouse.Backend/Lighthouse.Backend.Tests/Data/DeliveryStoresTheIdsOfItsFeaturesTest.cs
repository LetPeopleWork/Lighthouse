using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// A Delivery stores the ids of its Features in the table that always held them, and has no way to load the Features
    /// themselves. What is stored stays the same: when its Features change, when somebody archives or deletes it while a
    /// refresh is under way, and when a Feature or a Delivery is deleted. The links are read and set up as rows of that
    /// table. Runs on a SQLite database of the test's own, with no web host.
    /// </summary>
    [TestFixture]
    public class DeliveryStoresTheIdsOfItsFeaturesTest
    {
        private const int Payments = 1;

        private const int Checkout = 21;

        private const int Refunds = 22;

        private const int Reporting = 23;

        private const int SpringLaunch = 31;

        private const int AutumnLaunch = 32;

        private const string Promised = "Promised";

        private static readonly int[] CheckoutAndRefunds = [Checkout, Refunds];

        private static readonly int[] CheckoutAndReporting = [Checkout, Reporting];

        private static readonly DateTime TheEndOfApril = new(2026, 4, 30, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime TheDayItWasArchived = new(2026, 3, 17, 0, 0, 0, DateTimeKind.Utc);

        private static readonly FakeLighthouseClock The17thOfMarch = new(new DateTimeOffset(2026, 3, 17, 12, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc);

        private ServicePortHarness harness = null!;

        /// <summary>
        /// Spring Launch and Autumn Launch each hold Checkout and Refunds. The rule of both Deliveries picks Checkout and
        /// Reporting, so the next refresh takes Refunds out and puts Reporting in.
        /// </summary>
        [SetUp]
        public async Task StoreTwoDeliveriesWhoseRulePicksOtherFeaturesThanTheyHold()
        {
            harness = UnitPorts.NewHarness(RegisterWhatRefreshesEditsAndDeletesDeliveries);
            var connection = await UnitPorts.AConnection(harness);
            var payments = UnitPorts.APortfolio(Payments, "Payments", connection);
            var checkout = AFeature(Checkout, "Checkout", Promised, payments);
            var refunds = AFeature(Refunds, "Refunds", "Not promised", payments);
            var reporting = AFeature(Reporting, "Reporting", Promised, payments);

            await UnitPorts.Stored(harness, context =>
            {
                context.Portfolios.Add(payments);
                context.Features.AddRange(checkout, refunds, reporting);
                context.Deliveries.AddRange(ADeliveryWithARule(SpringLaunch, "Spring Launch"), ADeliveryWithARule(AutumnLaunch, "Autumn Launch"));
            });
            await UnitPorts.Stored(harness, context =>
            {
                PutInto(context, SpringLaunch, Checkout);
                PutInto(context, SpringLaunch, Refunds);
                PutInto(context, AutumnLaunch, Checkout);
                PutInto(context, AutumnLaunch, Refunds);
            });
        }

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        // ---- What a Delivery can reach ----

        [Test]
        public void ADeliveryHoldsTheIdsOfItsFeaturesAndCannotLoadTheFeaturesThemselves()
        {
            Assert.That(WaysFromADeliveryToAFeature(), Is.Empty,
                "A Delivery still leads to its Features through the ways named here, so loading a Delivery can load Features that another context owns. "
                + "Keep only the ids of the Features on the Delivery, in the table that holds them today.");
        }

        // ---- The Features of a Delivery change ----

        [Test]
        public async Task ARefreshThatTakesOneFeatureOutAndPutsAnotherInStoresExactlyTheNewFeaturesAndBothReadsBringThem()
        {
            var versionBefore = VersionOf(SpringLaunch);

            await WhenARefreshRuns();

            AssertItHolds(SpringLaunch, CheckoutAndReporting);
            AssertBothReadsBring(SpringLaunch, CheckoutAndReporting);
            AssertTheVersionMoved(versionBefore, VersionOf(SpringLaunch));
        }

        [Test]
        public async Task AnEditThatTakesOneFeatureOutAndPutsAnotherInStoresExactlyTheNewFeaturesAndBothReadsBringThem()
        {
            await WhenTheFeaturesArePickedByHand(SpringLaunch, Reporting, Checkout);

            AssertItHolds(SpringLaunch, CheckoutAndReporting);
            AssertBothReadsBring(SpringLaunch, CheckoutAndReporting);
            AssertItHolds(AutumnLaunch, CheckoutAndRefunds);
        }

        [Test]
        public async Task ARefreshThatFindsTheSameFeaturesInAnotherOrderWritesNothingAndKeepsTheVersion()
        {
            await WhenARefreshRuns();
            var versionBefore = VersionOf(SpringLaunch);

            var written = await harness.Writes.DuringAsync(() => WhenARefreshRuns());

            AssertNothingWasWritten(written);
            Assert.That(VersionOf(SpringLaunch), Is.EqualTo(versionBefore),
                "A refresh that found the same Features moved the version of the Delivery. Somebody who has it open can then not save. "
                + "Leave the version alone unless the set of Features changed.");
            AssertItHolds(SpringLaunch, CheckoutAndReporting);
        }

        // ---- Somebody changes the Delivery while a refresh is under way ----

        [Test]
        public async Task ADeliveryArchivedDuringARefreshThatTookOneFeatureOutAndPutOneInKeepsItsFeaturesAlsoAfterTheNextSaveAndTheOtherGetsItsNewOnes()
        {
            using var refresh = ARefreshUnderWay();
            await WhenTheDeliveryIsArchivedElsewhere(SpringLaunch);

            refresh.PicksTheFeaturesAgain();
            var saved = await refresh.SavesTheDeliveries();
            await refresh.SavesSomethingElse();

            AssertTheRefreshLetGo(saved);
            AssertItHolds(SpringLaunch, CheckoutAndRefunds);
            AssertItIsStillArchived(SpringLaunch);
            AssertItHolds(AutumnLaunch, CheckoutAndReporting);
        }

        [Test]
        public async Task ADeliveryDeletedDuringARefreshStaysDeletedWithoutFeaturesAndTheOtherGetsItsNewOnesWithTheNextSave()
        {
            using var refresh = ARefreshUnderWay();
            await WhenTheDeliveryIsDeleted(SpringLaunch);

            refresh.PicksTheFeaturesAgain();
            var saved = await refresh.SavesTheDeliveries();
            await refresh.SavesSomethingElse();

            AssertTheRefreshLetGo(saved);
            AssertItIsGone(SpringLaunch);
            AssertItHolds(AutumnLaunch, CheckoutAndReporting);
        }

        [Test]
        public async Task AFeatureDeletedDuringARefreshThatTakesItOutOfADeliveryDoesNotStopTheRefreshFromStoringTheNewFeatures()
        {
            using var refresh = ARefreshUnderWay();
            refresh.PicksTheFeaturesAgain();
            await WhenTheFeatureIsDeletedElsewhere(Refunds);

            var saved = await refresh.SavesTheDeliveries();

            Assert.That(saved, Is.True, "The refresh let go of a Delivery nobody changed. A Feature that is gone anyway is no reason to. Save the rest.");
            AssertItHolds(SpringLaunch, CheckoutAndReporting);
        }

        // ---- Something is deleted ----

        [Test]
        public async Task DeletingAFeatureTakesItOutOfEveryDeliveryAndLeavesTheDeliveriesAndTheirOtherFeatures()
        {
            await WhenTheFeatureIsDeletedElsewhere(Refunds);

            AssertItHolds(SpringLaunch, Checkout);
            AssertItHolds(AutumnLaunch, Checkout);
            AssertBothReadsBring(SpringLaunch, Checkout);
        }

        [Test]
        public async Task DeletingADeliveryThatARefreshHasJustGivenNewFeaturesWorksAndLeavesTheFeaturesAndTheOtherDelivery()
        {
            using var refresh = ARefreshUnderWay();
            refresh.PicksTheFeaturesAgain();
            await refresh.SavesTheDeliveries();

            await WhenTheDeliveryIsDeleted(SpringLaunch);

            AssertItIsGone(SpringLaunch);
            AssertItHolds(AutumnLaunch, CheckoutAndReporting);
            Assert.That(StoredFeatures(), Is.EqualTo(new[] { Checkout, Refunds, Reporting }),
                "Deleting a Delivery deleted a Feature. A Feature belongs to nobody's Delivery. Delete the Delivery and the rows that link it, and no Feature.");
        }

        // ---- The state a test starts from ----

        private static Feature AFeature(int id, string name, string type, Portfolio heldBy)
        {
            var feature = UnitPorts.AFeature(id, name);
            feature.Type = type;
            feature.UpperUnits.Add(heldBy);

            return feature;
        }

        private static Delivery ADeliveryWithARule(int id, string name)
            => new(name, TheEndOfApril, Payments)
            {
                Id = id,
                SelectionMode = DeliverySelectionMode.RuleBased,
                RuleSchemaVersion = WorkItemRuleSet.SchemaVersion,
                RuleDefinitionJson = WorkItemRuleSetJson.Serialize(new WorkItemRuleSet
                {
                    Conditions = [new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "equals", Value = Promised }],
                }),
            };

        private static void PutInto(LighthouseAppContext context, int deliveryId, int featureId)
            => context.Database.ExecuteSql($"INSERT INTO DeliveryFeature (DeliveryId, FeaturesId) VALUES ({deliveryId}, {featureId})");

        private static void RegisterWhatRefreshesEditsAndDeletesDeliveries(IServiceCollection services)
        {
            services.AddForecasting();
            services.AddWorkItems();
            services.AddPromises();
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddSingleton<ILighthouseClock>(The17thOfMarch);
            services.AddSingleton(HighestIdFirst());
            services.AddSingleton(SomebodyWhoMayDoAnything());

            // Refreshing, editing and deleting ask these nothing.
            services.AddSingleton(Mock.Of<IBlackoutPeriodService>());
            services.AddSingleton(Mock.Of<IDeliverySourceResolver>());
        }

        private static IFeatureOrdering HighestIdFirst()
        {
            var ordering = new Mock<IFeatureOrdering>();
            ordering.Setup(order => order.Order(It.IsAny<IEnumerable<Feature>>()))
                .Returns((IEnumerable<Feature> features) => features.OrderByDescending(feature => feature.Id));

            return ordering.Object;
        }

        private static IRbacAdministrationService SomebodyWhoMayDoAnything()
        {
            var access = new Mock<IRbacAdministrationService>();
            access.Setup(service => service.CanSatisfyRequirementAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<RbacGuardRequirement>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            return access.Object;
        }

        // ---- What is done ----

        private ARefresh ARefreshUnderWay() => new(harness.NewScope());

        private async Task WhenARefreshRuns()
        {
            using var refresh = ARefreshUnderWay();
            refresh.PicksTheFeaturesAgain();
            await refresh.SavesTheDeliveries();
        }

        private async Task WhenTheFeaturesArePickedByHand(int deliveryId, params int[] features)
        {
            using var scope = harness.NewScope();
            var answer = await TheScreen(scope).UpdateDelivery(deliveryId, new UpdateDeliveryRequest
            {
                Name = "Spring Launch",
                Date = TheEndOfApril,
                SelectionMode = DeliverySelectionMode.Manual,
                FeatureIds = [.. features],
            });

            Assert.That(answer, Is.InstanceOf<OkResult>(), "The Delivery could not be edited. It must take any Features of its Portfolio.");
        }

        private async Task WhenTheDeliveryIsDeleted(int deliveryId)
        {
            using var scope = harness.NewScope();
            var answer = await TheScreen(scope).DeleteDelivery(deliveryId);

            Assert.That(answer, Is.InstanceOf<NoContentResult>(), "The Delivery could not be deleted. A Delivery can be deleted whatever Features it holds.");
        }

        private async Task WhenTheDeliveryIsArchivedElsewhere(int deliveryId)
        {
            using var scope = harness.NewScope();
            var deliveries = Deliveries(scope);
            deliveries.GetByIdForUpdate(deliveryId)!.Archive(TheDayItWasArchived);
            await deliveries.Save();
        }

        private async Task WhenTheFeatureIsDeletedElsewhere(int featureId)
        {
            using var scope = harness.NewScope();
            var context = Database(scope);
            context.Features.Remove(await context.Features.SingleAsync(feature => feature.Id == featureId));
            await context.SaveChangesAsync();
        }

        // The container builds the controller, so what the controller asks for may change without these tests.
        private static DeliveriesController TheScreen(IServiceScope scope) => ActivatorUtilities.CreateInstance<DeliveriesController>(scope.ServiceProvider, OpenToTheReader.EveryUnitOf(scope.ServiceProvider));

        /// <summary>A refresh that has read the Deliveries of the Portfolio and has not saved them yet.</summary>
        private sealed class ARefresh(IServiceScope scope) : IDisposable
        {
            private readonly IDeliveryRepository deliveries = Deliveries(scope);

            private readonly RecordableDeliveries read = Deliveries(scope).GetRecordableByUpperUnit(Payments);

            private readonly Portfolio portfolio = scope.ServiceProvider.GetRequiredService<IUnitReader>().FindUpperUnit(Payments)!;

            public void PicksTheFeaturesAgain()
                => scope.ServiceProvider.GetRequiredService<IDeliveryRuleService>().RecomputeRuleBasedDeliveries(
                    portfolio,
                    scope.ServiceProvider.GetRequiredService<IConnectionReader>().Find(portfolio.WorkTrackingSystemConnectionId)!,
                    read);

            public Task<bool> SavesTheDeliveries() => deliveries.TrySaveRecomputedDeliveries();

            public async Task SavesSomethingElse()
            {
                portfolio.Name = "Payments, refreshed";
                await Assert.ThatAsync(() => deliveries.Save(), Throws.Nothing,
                    "A refresh that let go of a Delivery could not save the rest of its work. Let go of everything that belongs to the Delivery.");
            }

            public void Dispose() => scope.Dispose();
        }

        // ---- What is observed ----

        private List<string> WaysFromADeliveryToAFeature()
        {
            using var scope = harness.NewScope();
            var model = Database(scope).Model;
            var ways = new List<string>();
            var seen = new HashSet<IEntityType>();
            var toVisit = new Queue<IEntityType>([model.FindEntityType(typeof(Delivery))!]);

            while (toVisit.TryDequeue(out var entity))
            {
                if (!seen.Add(entity))
                {
                    continue;
                }

                foreach (var navigation in entity.GetNavigations().Cast<INavigationBase>().Concat(entity.GetSkipNavigations()))
                {
                    if (navigation.TargetEntityType.ClrType == typeof(Feature))
                    {
                        ways.Add($"{entity.ShortName()}.{navigation.Name}");
                    }
                    else
                    {
                        toVisit.Enqueue(navigation.TargetEntityType);
                    }
                }
            }

            return ways;
        }

        private List<int> StoredLinksOf(int deliveryId)
        {
            using var scope = harness.NewScope();

            return [.. Database(scope).Database.SqlQuery<int>($"SELECT FeaturesId AS Value FROM DeliveryFeature WHERE DeliveryId = {deliveryId} ORDER BY FeaturesId")];
        }

        private List<int> StoredFeatures()
        {
            using var scope = harness.NewScope();

            return [.. Database(scope).Features.Select(feature => feature.Id).Order()];
        }

        private Delivery? StoredDelivery(int deliveryId)
        {
            using var scope = harness.NewScope();

            return Database(scope).Deliveries.AsNoTracking().SingleOrDefault(delivery => delivery.Id == deliveryId);
        }

        private Guid VersionOf(int deliveryId) => StoredDelivery(deliveryId)!.ConcurrencyToken;

        private void AssertItHolds(int deliveryId, params int[] features)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(StoredDelivery(deliveryId), Is.Not.Null, $"Delivery {deliveryId} is gone. Nothing here deletes it. Keep it.");
                Assert.That(StoredLinksOf(deliveryId), Is.EqualTo(features),
                    $"Delivery {deliveryId} does not hold exactly the Features it should. What a Delivery promises must not change unnoticed. "
                    + "Store the Features it was given, and drop together every change of a Delivery that somebody else changed first.");
            }
        }

        private void AssertBothReadsBring(int deliveryId, params int[] features)
        {
            using var toShow = harness.NewScope();
            using var toEdit = harness.NewScope();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Deliveries(toShow).GetById(deliveryId)!.FeatureIds, Is.EqualTo(features),
                    "Reading the Delivery does not bring the ids of its Features, ascending. It would be shown with other Features than it holds. Read its links with it.");
                Assert.That(Deliveries(toEdit).GetByIdForUpdate(deliveryId)!.FeatureIds, Is.EqualTo(features),
                    "Reading the Delivery to edit it does not bring the ids of its Features, ascending. Saving it could then empty it. Read its links with it.");
            }
        }

        private static void AssertTheVersionMoved(Guid before, Guid after)
            => Assert.That(after, Is.Not.EqualTo(before),
                "The Features of the Delivery changed and its version did not. Two people could then overwrite each other. Move the version when the set of Features changes.");

        private static void AssertNothingWasWritten(WritesSeen written)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(written.StatementsThatWrote, Is.Empty, "A refresh that found the same Features wrote to the database. Nothing changed, so write nothing.");
                Assert.That(written.TheFileChanged, Is.False, "A refresh that found the same Features changed the database. Nothing changed, so write nothing.");
            }
        }

        private static void AssertTheRefreshLetGo(bool saved)
            => Assert.That(saved, Is.False,
                "The refresh did not say that it let go of a Delivery somebody else changed. Its caller must know. Answer false.");

        private void AssertItIsStillArchived(int deliveryId)
            => Assert.That(StoredDelivery(deliveryId)!.ArchivedOn, Is.EqualTo(TheDayItWasArchived),
                "The Delivery lost the day it was archived. The refresh must not bring an archived Delivery back. Let go of it.");

        private void AssertItIsGone(int deliveryId)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(StoredDelivery(deliveryId), Is.Null, $"Delivery {deliveryId} is still there. It was deleted. Delete it for good.");
                Assert.That(StoredLinksOf(deliveryId), Is.Empty, $"The deleted Delivery {deliveryId} still links Features. Its links go with it.");
            }
        }

        private static LighthouseAppContext Database(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

        private static IDeliveryRepository Deliveries(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
    }
}
