using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.DTO.Archived;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.Promises.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ArchivedDeliveries
{
    /// <summary>
    /// Archiving a Delivery pins one complete record of how it read on the day it closed, and that record stays the only
    /// one however often the Delivery is archived and brought back. The Delivery holds the Checkout Feature, of which the
    /// Team Alpha has 3 of 10 Work Items left and a forecast. The scenarios archive, bring back, edit and delete through
    /// the Delivery service over a database of their own, with no web host.
    /// </summary>
    [TestFixture]
    public class DeliveryClosureRecordTest
    {
        private const int TotalWorkItems = 10;

        private const int RemainingWorkItems = 3;

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase() => harness = new ServicePortHarness(RegisterWhatTheDeliveriesUse);

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task Archive_WhenNoSnapshotWasEverRecorded_PinsOneCompleteRecord()
        {
            var deliveryId = await GivenADeliveryWithForecastableWork();

            ThenItIsOk(await Archive(deliveryId, null));

            var pin = (await ClosureRecordsFor(deliveryId)).Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(pin.ArchivedOn, Is.EqualTo(Today));
                Assert.That(pin.TargetDateAtClosure, Is.Not.Null);
                Assert.That(pin.TotalWork, Is.EqualTo(TotalWorkItems));
                Assert.That(pin.DoneWork, Is.EqualTo(TotalWorkItems - RemainingWorkItems));
                Assert.That(pin.RemainingWork, Is.EqualTo(RemainingWorkItems));
                Assert.That(pin.LikelihoodPercentage, Is.Not.Null);
                Assert.That(pin.WhenDistributionJson, Is.Not.Null);
                Assert.That(pin.FeatureBreakdownJson, Is.Not.Null);
                Assert.That(pin.HasSufficientData, Is.True);
                Assert.That(pin.SelectionMode, Is.EqualTo(DeliverySelectionMode.Manual));
            }
        }

        [Test]
        public async Task ArchiveUnarchiveArchive_WithinOneDay_LeavesExactlyOnePin()
        {
            var deliveryId = await GivenADeliveryWithForecastableWork();

            ThenItIsOk(await Archive(deliveryId, null));
            ThenItIsOk(await Unarchive(deliveryId));
            ThenItIsOk(await Archive(deliveryId, null));

            Assert.That(await ClosureRecordsFor(deliveryId), Has.Count.EqualTo(1));
        }

        [Test]
        public async Task Unarchive_PutsTheDeliveryBackOnTheActiveListAndLeavesThePin()
        {
            var deliveryId = await GivenADeliveryWithForecastableWork();
            ThenItIsOk(await Archive(deliveryId, null));

            ThenItIsOk(await Unarchive(deliveryId));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await ArchivedOnFor(deliveryId), Is.Null);
                Assert.That(await ClosureRecordsFor(deliveryId), Has.Count.EqualTo(1));
            }
        }

        [Test]
        public async Task ArchiveUnarchiveArchive_WithAFeatureAddedInBetween_KeepsTheNewerRecordAndOnlyThat()
        {
            var deliveryId = await GivenADeliveryWithForecastableWork();
            ThenItIsOk(await Archive(deliveryId, null));
            var workAtFirstClosure = (await ClosureRecordsFor(deliveryId)).Single().TotalWork;

            ThenItIsOk(await Unarchive(deliveryId));
            await GivenAnotherFeatureOnTheUnit();
            ThenItIsOk(await Edit(deliveryId, "Q3 Launch", null));
            ThenItIsOk(await Archive(deliveryId, null));

            var pins = await ClosureRecordsFor(deliveryId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(pins, Has.Count.EqualTo(1));
                Assert.That(pins.Single().TotalWork, Is.EqualTo(workAtFirstClosure * 2));
                Assert.That(pins.Single().FeatureBreakdownJson, Does.Contain("Reporting"));
            }
        }

        /// <summary>
        /// One row per Delivery is what makes two competing records impossible, rather than a rule somewhere that says to
        /// overwrite. Asserted rather than assumed, because a later migration that widened the key would leave every other
        /// scenario here still passing.
        /// </summary>
        [Test]
        public async Task ASecondRecordForTheSameDelivery_CannotBeStoredAtAll()
        {
            var deliveryId = await GivenADeliveryWithForecastableWork();
            ThenItIsOk(await Archive(deliveryId, null));

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.DeliveryClosureRecords.Add(new DeliveryClosureRecord { DeliveryId = deliveryId, ArchivedOn = Today });

            await Assert.ThatAsync(() => context.SaveChangesAsync(), Throws.InstanceOf<DbUpdateException>());
        }

        [Test]
        public async Task MetricsHistory_ArchivedDelivery_StaysReadableAndStopsOnTheDayItClosed()
        {
            var deliveryId = await GivenADeliveryWithForecastableWork();
            await GivenDaysOfHistory(deliveryId, days: 11);
            ThenItIsOk(await Archive(deliveryId, null));

            var atClosure = await MetricsHistoryPointDates(deliveryId);

            for (var refresh = 0; refresh < 3; refresh++)
            {
                await WhenTheUnitHoldingItIsRefreshed(deliveryId);
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(atClosure, Has.Count.EqualTo(11));
                Assert.That(atClosure[^1], Is.EqualTo(Today));
                Assert.That(await MetricsHistoryPointDates(deliveryId), Is.EqualTo(atClosure));
            }
        }

        [Test]
        public async Task Archive_CarryingATokenAnEditHasAlreadySuperseded_IsRefusedAsAConflict()
        {
            var deliveryId = await GivenADeliveryWithForecastableWork();
            var staleToken = await ConcurrencyTokenFor(deliveryId);
            ThenItIsOk(await Edit(deliveryId, "Renamed By Somebody Else", staleToken));

            await Assert.ThatAsync(() => Archive(deliveryId, staleToken), Throws.InstanceOf<DbUpdateConcurrencyException>());

            Assert.That(await ArchivedOnFor(deliveryId), Is.Null);
        }

        [Test]
        public async Task Delete_AnArchivedDelivery_StillRemovesItAndTakesThePinWithIt()
        {
            var deliveryId = await GivenADeliveryWithForecastableWork();
            ThenItIsOk(await Archive(deliveryId, null));

            IActionResult answer;
            using (var scope = harness.NewScope())
            {
                answer = await TheDeliveryService(scope.ServiceProvider).DeleteDelivery(deliveryId);
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<NoContentResult>());
                Assert.That(await ClosureRecordsFor(deliveryId), Is.Empty);
            }
        }

        // --- Given ---

        private static void RegisterWhatTheDeliveriesUse(IServiceCollection services)
        {
            var blackouts = new Mock<IBlackoutPeriodService>();
            blackouts.Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.CanSatisfyRequirementAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<RbacGuardRequirement>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            var license = new Mock<ILicenseService>();
            license.Setup(service => service.CanUsePremiumFeatures()).Returns(true);

            services.AddForecasting();
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<DeliveryContentsReader>();
            services.AddScoped(_ =>
            {
                var ordering = new Mock<IFeatureOrdering>();
                ordering.Setup(order => order.Order(It.IsAny<IEnumerable<Feature>>())).Returns((IEnumerable<Feature> items) => items);
                return ordering.Object;
            });
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<DeliveryMetricValuesProjector>();
            services.AddScoped(_ => blackouts.Object);
            services.AddScoped(_ => Mock.Of<IBlockedItemService>());
            services.AddScoped(_ => rights.Object);
            services.AddScoped(_ => license.Object);
        }

        private async Task<int> GivenADeliveryWithForecastableWork()
        {
            var unitId = await GivenAUnitWithOneForecastableFeature();

            using var scope = harness.NewScope();
            var answer = await TheDeliveryService(scope.ServiceProvider).CreateDelivery(unitId, ADeliveryOfEveryFeature("Q3 Launch", null, scope.ServiceProvider));
            ThenItIsOk(answer);

            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Deliveries.Select(delivery => delivery.Id).SingleAsync();
        }

        private async Task<int> GivenAUnitWithOneForecastableFeature()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira };
            var team = new Team { Name = "Team Alpha", StoredOn = connection };
            var unit = new Portfolio { Name = "Test Portfolio", StoredOn = connection };
            context.Teams.Add(team);
            context.Portfolios.Add(unit);
            await context.SaveChangesAsync();

            await GivenAForecastableFeatureOn(scope.ServiceProvider, unit, team, "Checkout", "FTR-1", "11");

            return unit.Id;
        }

        private async Task GivenAnotherFeatureOnTheUnit()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            await GivenAForecastableFeatureOn(scope.ServiceProvider, context.Portfolios.Single(), context.Teams.Single(), "Reporting", "FTR-2", "12");
        }

        private static async Task GivenAForecastableFeatureOn(IServiceProvider services, Portfolio unit, Team team, string name, string reference, string order)
        {
            var context = services.GetRequiredService<LighthouseAppContext>();
            var feature = new Feature([(team, RemainingWorkItems, TotalWorkItems)]) { Name = name, ReferenceId = reference, Order = order };
            feature.IsHeldBy(unit);
            context.Features.Add(feature);
            await context.SaveChangesAsync();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);

            var simulation = new SimulationResult();
            simulation.SimulationResults[10] = 9000;
            simulation.SimulationResults[20] = 1000;
            var store = services.GetRequiredService<IItemForecastStore>();
            var forecasts = await store.ForecastsToReplace([feature.Id], CancellationToken.None);
            forecasts[feature.Id].ReplaceCompletion([new WhenForecast(simulation, DateTime.UtcNow) { HasSufficientData = true, TeamId = team.Id }]);
            await store.SaveReplaced(CancellationToken.None);
        }

        private async Task GivenDaysOfHistory(int deliveryId, int days)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var today = DateOnly.FromDateTime(Today);

            for (var daysAgo = days - 1; daysAgo >= 0; daysAgo--)
            {
                context.DeliveryMetricSnapshots.Add(new DeliveryMetricSnapshot
                {
                    DeliveryId = deliveryId,
                    RecordedDay = today.AddDays(-daysAgo),
                    RecordedAt = Today.AddDays(-daysAgo),
                    TotalWork = TotalWorkItems,
                    DoneWork = TotalWorkItems - RemainingWorkItems,
                    RemainingWork = RemainingWorkItems,
                });
            }

            await context.SaveChangesAsync();
        }

        // --- When ---

        private async Task<IActionResult> Archive(int deliveryId, Guid? concurrencyToken)
        {
            using var scope = harness.NewScope();
            return await TheDeliveryService(scope.ServiceProvider).ArchiveDelivery(deliveryId, new ArchiveDeliveryRequest { ConcurrencyToken = concurrencyToken });
        }

        private async Task<IActionResult> Unarchive(int deliveryId)
        {
            using var scope = harness.NewScope();
            return await TheDeliveryService(scope.ServiceProvider).UnarchiveDelivery(deliveryId, new ArchiveDeliveryRequest());
        }

        private async Task<IActionResult> Edit(int deliveryId, string name, Guid? concurrencyToken)
        {
            using var scope = harness.NewScope();
            return await TheDeliveryService(scope.ServiceProvider).UpdateDelivery(deliveryId, ADeliveryOfEveryFeature(name, concurrencyToken, scope.ServiceProvider));
        }

        private async Task WhenTheUnitHoldingItIsRefreshed(int deliveryId)
        {
            using var scope = harness.NewScope();
            var recorder = ActivatorUtilities.CreateInstance<DeliveryMetricSnapshotRecordingHandler>(scope.ServiceProvider);
            await recorder.HandleAsync(new PortfolioForecastsUpdated(await UnitOf(deliveryId)), CancellationToken.None);
        }

        // The Delivery service of the product, built as the host builds it; what archiving does not use is a double.
        private static DeliveriesController TheDeliveryService(IServiceProvider services)
        {
            var constructor = typeof(DeliveriesController).GetConstructors().Single();
            var arguments = constructor.GetParameters()
                .Select(parameter => parameter.ParameterType == typeof(UnitsOpenToReaderLookup)
                    ? OpenToTheReader.EveryUnitOf(services)
                    : services.GetService(parameter.ParameterType) ?? ADoubleOf(parameter.ParameterType))
                .ToArray();

            return (DeliveriesController)constructor.Invoke(arguments);
        }

        private static object ADoubleOf(Type type) => ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!).Object;

        // --- Then ---

        private static void ThenItIsOk(IActionResult answer)
            => Assert.That(answer, Is.InstanceOf<OkResult>(), $"The Delivery service refused the step: {answer}.");

        private DateTime Today
        {
            get
            {
                using var scope = harness.NewScope();
                return scope.ServiceProvider.GetRequiredService<ILighthouseClock>().TodayAsUtcMidnight;
            }
        }

        private UpdateDeliveryRequest ADeliveryOfEveryFeature(string name, Guid? concurrencyToken, IServiceProvider services)
            => new()
            {
                Name = name,
                Date = Today.AddDays(30),
                FeatureIds = [.. services.GetRequiredService<LighthouseAppContext>().Features.Select(feature => feature.Id)],
                SelectionMode = DeliverySelectionMode.Manual,
                ConcurrencyToken = concurrencyToken,
            };

        private async Task<Guid> ConcurrencyTokenFor(int deliveryId)
        {
            using var scope = harness.NewScope();
            var answer = (OkObjectResult)await TheDeliveryService(scope.ServiceProvider).GetByUpperUnit(await UnitOf(deliveryId));
            return ((PortfolioDeliveriesDto)answer.Value!).Active.Single(delivery => delivery.Id == deliveryId).ConcurrencyToken;
        }

        private async Task<int> UnitOf(int deliveryId)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Deliveries
                .Where(delivery => delivery.Id == deliveryId)
                .Select(delivery => delivery.UpperUnitId)
                .SingleAsync();
        }

        private async Task<DateTime?> ArchivedOnFor(int deliveryId)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Deliveries
                .Where(delivery => delivery.Id == deliveryId)
                .Select(delivery => delivery.ArchivedOn)
                .SingleAsync();
        }

        private async Task<List<DateTime>> MetricsHistoryPointDates(int deliveryId)
        {
            using var scope = harness.NewScope();
            var answer = await TheDeliveryService(scope.ServiceProvider).GetMetricsHistory(deliveryId);
            Assert.That(answer, Is.InstanceOf<OkObjectResult>(), $"The history of Delivery {deliveryId} could not be read: {answer}.");
            return [.. ((DeliveryMetricsHistoryDto)((OkObjectResult)answer).Value!).Points.Select(point => point.Date)];
        }

        private async Task<List<DeliveryClosureRecord>> ClosureRecordsFor(int deliveryId)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().DeliveryClosureRecords
                .Where(record => record.DeliveryId == deliveryId)
                .ToListAsync();
        }
    }
}
