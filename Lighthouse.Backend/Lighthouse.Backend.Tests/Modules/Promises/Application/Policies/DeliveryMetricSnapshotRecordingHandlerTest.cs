using System.Text.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.Promises.Application.Policies;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Tests.Modules.Promises.Application.Policies
{
    [TestFixture]
    public class DeliveryMetricSnapshotRecordingHandlerTest
    {
        private static readonly int[] ExpectedWhenPercentiles = [50, 70, 85, 95];

        private const int KnownForecastDays = 30;

        /// <summary>Mirrors the recorder's own headroom past the last delivery.</summary>
        private const int CalendarHeadroomDays = 14;

        private const int SingleBucketTrials = 100;

        private const double CertainSingleBucketLikelihood = 100.0;

        // The recorder's calendar day is pinned here and read back from the SAME clock the subject
        // was handed. Taking it from the machine's clock in the assertions would make them hold for
        // every possible value of "today", so they could not see the recorded day move.
        // Delivery's constructor validates its target date against the real wall clock, so seeded
        // delivery dates deliberately stay on DateTime.UtcNow. They are not the subject here: the
        // recorded DAY KEY is, and that is read from the clock on both sides of every assertion.
        private static readonly DateTimeOffset FixedInstant = new(2026, 3, 17, 9, 30, 0, TimeSpan.Zero);

        private static readonly int[] TheThreeUnitsOfTheDeliveries = [3, 5, 8];

        private ServicePortHarness harness = null!;
        private IServiceScope scope = null!;
        private FakeLighthouseClock clock = null!;

        [SetUp]
        public void Init()
        {
            clock = new FakeLighthouseClock(FixedInstant, TimeZoneInfo.Utc);

            harness = new ServicePortHarness(RegisterWhatTheRecorderReads);
            scope = harness.NewScope();
        }

        [TearDown]
        public void RemoveTheTestsDatabase()
        {
            scope.Dispose();
            harness.Dispose();
        }

        private void RegisterWhatTheRecorderReads(IServiceCollection services)
        {
            services.AddSingleton<ILighthouseClock>(clock);
            services.AddScoped<ItemForecastStore>();
            services.AddScoped<IItemForecastReader>(provider => provider.GetRequiredService<ItemForecastStore>());
            services.AddScoped<IItemForecastStore>(provider => provider.GetRequiredService<ItemForecastStore>());
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped(_ => NoBlackoutPeriods().Object);
            services.AddScoped<DeliveryMetricValuesProjector>();
            services.AddScoped<IFeatureWorkReader, FeatureWorkReader>();
            services.AddScoped(_ => ContentsOfADelivery.NoUpperItemOutlooks());
            services.AddScoped(_ => new Mock<IOrganisationStructureQuery>().Object);
            services.AddScoped<DeliveryContentsReader>();
            services.AddScoped<DeliveryMetricSnapshotRecordingHandler>();
        }

        private static Mock<IBlackoutPeriodService> NoBlackoutPeriods()
        {
            var blackoutPeriodService = new Mock<IBlackoutPeriodService>();
            blackoutPeriodService
                .Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(new List<BlackoutPeriod>());
            return blackoutPeriodService;
        }

        [Test]
        public async Task HandleAsync_DeliveryWithKnownCounts_RecordsTodaysBacklogDoneAndRemaining()
        {
            var fixture = await SeedDeliveryWithKnownCounts();

            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(snapshot.TotalWork, Is.EqualTo(fixture.ExpectedTotalWork));
                Assert.That(snapshot.DoneWork, Is.EqualTo(fixture.ExpectedDoneWork));
                Assert.That(snapshot.RemainingWork, Is.EqualTo(fixture.ExpectedTotalWork - fixture.ExpectedDoneWork));
            }
        }

        [Test]
        public async Task HandleAsync_RunTwiceSameDay_IsIdempotentOnDeliveryAndDate()
        {
            var fixture = await SeedDeliveryWithKnownCounts();

            await HandlePortfolioForecastsUpdated(fixture);
            await HandlePortfolioForecastsUpdated(fixture);

            Assert.That(await TodaysSnapshotRowCount(fixture), Is.EqualTo(1));
        }

        [Test]
        public async Task HandleAsync_DeliverySpanningMultipleFeatures_RecordsSummedWorkAcrossThemNotASingleFeature()
        {
            var fixture = await SeedDeliveryWithTwoFeatures();

            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(snapshot.TotalWork, Is.EqualTo(fixture.ExpectedTotalWork));
                Assert.That(snapshot.RemainingWork, Is.EqualTo(fixture.ExpectedTotalWork - fixture.ExpectedDoneWork));
                Assert.That(snapshot.DoneWork, Is.EqualTo(fixture.ExpectedDoneWork));
            }
        }

        [Test]
        public async Task HandleAsync_WhenSnapshotPersistenceFails_SwallowsAndLogsTheError()
        {
            var fixture = await SeedDeliveryWithKnownCounts();
            var persistenceFailure = new InvalidOperationException("snapshot store unavailable");
            var snapshotRepository = new Mock<IDeliveryMetricSnapshotRepository>();
            snapshotRepository
                .Setup(repository => repository.GetOrCreateForDay(It.IsAny<int>(), It.IsAny<DateOnly>()))
                .Returns(new DeliveryMetricSnapshot { DeliveryId = fixture.DeliveryId });
            snapshotRepository
                .Setup(repository => repository.Save())
                .ThrowsAsync(persistenceFailure);

            var blackoutPeriodService = new Mock<IBlackoutPeriodService>();
            blackoutPeriodService
                .Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(new List<BlackoutPeriod>());

            var logger = new Mock<ILogger<DeliveryMetricSnapshotRecordingHandler>>();
            var handler = new DeliveryMetricSnapshotRecordingHandler(
                scope.ServiceProvider.GetRequiredService<IDeliveryRepository>(),
                scope.ServiceProvider.GetRequiredService<DeliveryContentsReader>(),
                scope.ServiceProvider.GetRequiredService<IUnitReader>(),
                snapshotRepository.Object,
                new DeliveryMetricValuesProjector(blackoutPeriodService.Object),
                clock,
                logger.Object);

            await handler.HandleAsync(new PortfolioForecastsUpdated(fixture.PortfolioId), CancellationToken.None);

            logger.Verify(
                log => log.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    persistenceFailure,
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Test]
        public async Task HandleAsync_ItemReopenedSinceYesterday_LowersTodaysRecordedDone()
        {
            var fixture = await SeedDeliveryRecordedYesterdayThenReopenedAnItem();

            await HandlePortfolioForecastsUpdated(fixture);

            var (yesterday, today) = await YesterdayAndTodaySnapshots(fixture);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(today.DoneWork, Is.LessThan(yesterday.DoneWork));
                Assert.That(today.TotalWork, Is.EqualTo(yesterday.TotalWork));
            }
        }

        [Test]
        public async Task HandleAsync_NotBrokenDownFeature_RecordsExtrapolatedItemsAsEstimatedPortion()
        {
            var fixture = await SeedDeliveryWithNotBrokenDownFeature();

            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(snapshot.EstimatedItemCount, Is.EqualTo(fixture.ExpectedEstimatedItemCount));
                Assert.That(snapshot.EstimatedItemCount, Is.LessThan(snapshot.TotalWork));
            }
        }

        [Test]
        public async Task HandleAsync_FullyBrokenDownDelivery_RecordsNoEstimatedPortion()
        {
            var fixture = await SeedDeliveryWithKnownCounts();

            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            Assert.That(snapshot.EstimatedItemCount, Is.Null);
        }

        [Test]
        public async Task HandleAsync_NotBrokenDownFeatureRunTwiceSameDay_KeepsSingleRowWithSameEstimatedPortion()
        {
            var fixture = await SeedDeliveryWithNotBrokenDownFeature();

            await HandlePortfolioForecastsUpdated(fixture);
            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await TodaysSnapshotRowCount(fixture), Is.EqualTo(1));
                Assert.That(snapshot.EstimatedItemCount, Is.EqualTo(fixture.ExpectedEstimatedItemCount));
            }
        }

        [Test]
        public async Task HandleAsync_DeliveryWithForecastedFeature_RecordsLikelihoodAndWhenDistributionForToday()
        {
            var fixture = await SeedDeliveryWithForecastedFeature();

            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            var whenPoints = DeserializeWhenDistribution(snapshot.WhenDistributionJson);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(snapshot.LikelihoodPercentage, Is.EqualTo(fixture.ExpectedLikelihoodPercentage));
                Assert.That(whenPoints.Select(point => (int)point.Probability), Is.EquivalentTo(ExpectedWhenPercentiles));
                Assert.That(whenPoints.Select(point => point.ExpectedDate), Has.All.EqualTo(fixture.ExpectedWhenDate));
            }
        }

        [Test]
        public async Task HandleAsync_DeliveryWithoutUsableForecast_RecordsNullLikelihoodAndNullWhenDistribution()
        {
            var fixture = await SeedDeliveryWithoutUsableForecast();

            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(snapshot.LikelihoodPercentage, Is.Null);
                Assert.That(snapshot.WhenDistributionJson, Is.Null);
            }
        }

        [Test]
        public async Task HandleAsync_ForecastedDeliveryRunTwiceSameDay_OverwritesLikelihoodInPlace()
        {
            var fixture = await SeedDeliveryWithForecastedFeature();

            await HandlePortfolioForecastsUpdated(fixture);
            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await TodaysSnapshotRowCount(fixture), Is.EqualTo(1));
                Assert.That(snapshot.LikelihoodPercentage, Is.EqualTo(fixture.ExpectedLikelihoodPercentage));
            }
        }

        [Test]
        public async Task HandleAsync_DeliveryWithMultipleFeatures_RecordsPerFeatureCompletionAndLikelihoodBreakdown()
        {
            var fixture = await SeedDeliveryWithMixedFeatureBreakdown();

            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            var breakdown = DeserializeFeatureBreakdown(snapshot.FeatureBreakdownJson);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(breakdown.Select(entry => entry.ReferenceId), Is.EquivalentTo(fixture.ExpectedBreakdown.Select(entry => entry.ReferenceId)));
                Assert.That(breakdown, Is.EquivalentTo(fixture.ExpectedBreakdown));
            }
        }

        [Test]
        public async Task HandleAsync_FeatureWithoutAnyItems_IsExcludedFromTheBreakdown()
        {
            var fixture = await SeedDeliveryWithMixedFeatureBreakdown();

            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            var breakdown = DeserializeFeatureBreakdown(snapshot.FeatureBreakdownJson);
            Assert.That(breakdown.Select(entry => entry.ReferenceId), Has.None.EqualTo(fixture.EmptyFeatureReferenceId));
        }

        [Test]
        public async Task HandleAsync_DeliveryWithTargetDate_RecordsTargetDateAtSnapshot()
        {
            var fixture = await SeedDeliveryWithKnownCounts();
            var targetDate = await DeliveryTargetDate(fixture);

            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            Assert.That(snapshot.TargetDateAtSnapshot, Is.EqualTo(targetDate));
        }

        [Test]
        public async Task HandleAsync_TargetMovedAndRerunSameDay_RecordsMovedTargetInOneRow()
        {
            var fixture = await SeedDeliveryWithKnownCounts();
            await HandlePortfolioForecastsUpdated(fixture);

            var movedTarget = await MoveDeliveryTargetDate(fixture, daysToAdd: 14);
            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await TodaysSnapshotRowCount(fixture), Is.EqualTo(1));
                Assert.That(snapshot.TargetDateAtSnapshot, Is.EqualTo(movedTarget));
            }
        }

        [Test]
        public async Task HandleAsync_RetiredDelivery_StopsAddingDailyRowsForIt()
        {
            var fixture = await SeedDeliveryWithKnownCounts();
            await HandlePortfolioForecastsUpdated(fixture);
            var rowsWhenItWasRetired = await SnapshotRowCountFor(fixture.DeliveryId);

            await RetireDelivery(fixture);

            for (var refresh = 0; refresh < 5; refresh++)
            {
                await HandlePortfolioForecastsUpdated(fixture);
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rowsWhenItWasRetired, Is.EqualTo(1));
                Assert.That(await SnapshotRowCountFor(fixture.DeliveryId), Is.EqualTo(rowsWhenItWasRetired));
            }
        }

        [Test]
        public async Task HandleAsync_DeliveryBroughtBackAfterBeingRetired_StartsAddingDailyRowsAgain()
        {
            var fixture = await SeedDeliveryWithKnownCounts();
            await HandlePortfolioForecastsUpdated(fixture);
            await RetireDelivery(fixture);

            clock.SetInstant(FixedInstant.AddDays(1));
            await HandlePortfolioForecastsUpdated(fixture);
            var rowsWhileRetired = await SnapshotRowCountFor(fixture.DeliveryId);

            await BringDeliveryBack(fixture);
            await HandlePortfolioForecastsUpdated(fixture);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rowsWhileRetired, Is.EqualTo(1));
                Assert.That(await SnapshotRowCountFor(fixture.DeliveryId), Is.EqualTo(2));
                Assert.That(await TodaysSnapshotRowCount(fixture), Is.EqualTo(1));
            }
        }

        [Test]
        public async Task HandleAsync_RetiredDeliveryAlongsideALiveOne_KeepsRecordingTheLiveOne()
        {
            var (portfolio, team) = await SeedPortfolioWithTeam();
            var retiring = await SeedDeliveryWithWork(portfolio, team, remainingWork: 6, totalWork: 10);
            var live = await SeedDeliveryWithWork(portfolio, team, remainingWork: 2, totalWork: 8);
            var fixture = new RecorderFixture { PortfolioId = portfolio.Id, DeliveryId = retiring.Id };

            await RetireDelivery(fixture);
            await HandlePortfolioForecastsUpdated(fixture);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await SnapshotRowCountFor(retiring.Id), Is.Zero);
                Assert.That(await SnapshotRowCountFor(live.Id), Is.EqualTo(1));
            }
        }

        [Test]
        public async Task HandleAsync_DeliveryWithNoPlottableFeatures_RecordsNullFeatureBreakdown()
        {
            var fixture = await SeedDeliveryWithNoPlottableFeatures();

            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            Assert.That(snapshot.FeatureBreakdownJson, Is.Null);
        }

        [Test]
        public async Task HandleAsync_BreakdownDeliveryRunTwiceSameDay_OverwritesBreakdownInPlace()
        {
            var fixture = await SeedDeliveryWithMixedFeatureBreakdown();

            await HandlePortfolioForecastsUpdated(fixture);
            await HandlePortfolioForecastsUpdated(fixture);

            var snapshot = await TodaysSnapshot(fixture);
            var breakdown = DeserializeFeatureBreakdown(snapshot.FeatureBreakdownJson);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await TodaysSnapshotRowCount(fixture), Is.EqualTo(1));
                Assert.That(breakdown, Is.EquivalentTo(fixture.ExpectedBreakdown));
            }
        }

        /// <summary>
        /// The blackout window the recorder asks for has to span the whole forecast
        /// horizon, and both of its ends now come from the clock. If it stops short, every projected
        /// date past the end of the window is computed as if the team worked through the blackout,
        /// so the snapshot records dates the team was never going to hit. The window is invisible in
        /// the persisted row, which is why it is asserted at the port.
        /// </summary>
        [Test]
        public async Task HandleAsync_PortfolioWithoutDeliveries_AsksForBlackoutDaysOverTheHeadroomWindow()
        {
            var (handler, blackoutPeriodService) = HandlerOverDeliveriesDated();

            await handler.HandleAsync(new PortfolioForecastsUpdated(1), CancellationToken.None);

            VerifyBlackoutWindowEndsOn(blackoutPeriodService, CalendarHeadroomDays);
        }

        /// <summary>
        /// The horizon is the LATEST delivery, not the first one and not an arbitrary one: a
        /// portfolio is only finished when its last delivery is.
        /// </summary>
        [Test]
        public async Task HandleAsync_DeliveriesInTheFuture_ExtendsTheBlackoutWindowToTheLatestOne()
        {
            var (handler, blackoutPeriodService) = HandlerOverDeliveriesDated(10, 40);

            await handler.HandleAsync(new PortfolioForecastsUpdated(1), CancellationToken.None);

            VerifyBlackoutWindowEndsOn(blackoutPeriodService, 40 + CalendarHeadroomDays);
        }

        /// <summary>
        /// A portfolio whose deliveries have all come and gone still forecasts forward from today -
        /// anchoring on the last delivery date would ask for a window that ended in the past.
        /// </summary>
        [Test]
        public async Task HandleAsync_AllDeliveriesInThePast_KeepsTheBlackoutWindowAnchoredOnToday()
        {
            var (handler, blackoutPeriodService) = HandlerOverDeliveriesDated(-30);

            await handler.HandleAsync(new PortfolioForecastsUpdated(1), CancellationToken.None);

            VerifyBlackoutWindowEndsOn(blackoutPeriodService, CalendarHeadroomDays);
        }

        /// <summary>
        /// The names of the units every Delivery shows are read once for the whole recording, not once per
        /// Delivery: a portfolio with many Deliveries must not cost one names read each.
        /// </summary>
        [Test]
        public async Task HandleAsync_SeveralDeliveries_ReadsTheUnitNamesOnceForAllOfThem()
        {
            var unitReader = UnitReaderWithoutNames();
            var deliveries = TheThreeUnitsOfTheDeliveries
                .Select(unitId => DeliveryOfAFeatureOfUnit(unitId))
                .ToList();
            var handler = HandlerOver(deliveries, unitReader);

            await handler.HandleAsync(new PortfolioForecastsUpdated(1), CancellationToken.None);

            unitReader.Verify(
                reader => reader.NamesOf(It.Is<IReadOnlyCollection<int>>(ids => ids.Order().SequenceEqual(TheThreeUnitsOfTheDeliveries))),
                Times.Once);
            unitReader.Verify(reader => reader.NamesOf(It.IsAny<IReadOnlyCollection<int>>()), Times.Once);
        }

        private static Mock<IUnitReader> UnitReaderWithoutNames()
        {
            var unitReader = new Mock<IUnitReader>();
            unitReader.Setup(reader => reader.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns(UnitNames.None);
            return unitReader;
        }

        private static Delivery DeliveryOfAFeatureOfUnit(int unitId)
        {
            var delivery = new Delivery($"Release {unitId}", DateTime.UtcNow.AddDays(10), upperUnitId: 1);
            delivery.Hold([new Feature([(new Team { Id = unitId, Name = $"Team {unitId}" }, 1, 2)]) { Id = unitId, Name = $"Feature {unitId}", Order = "1" }]);
            return delivery;
        }

        private void VerifyBlackoutWindowEndsOn(Mock<IBlackoutPeriodService> blackoutPeriodService, int daysFromToday)
        {
            blackoutPeriodService.Verify(
                service => service.GetEffectiveBlackoutDays(
                    clock.TodayAsUtcMidnight,
                    clock.TodayAsUtcMidnight.AddDays(daysFromToday)),
                Times.Once);
        }

        /// <summary>
        /// Deliberately mock-driven rather than DB-seeded: <see cref="Delivery"/>'s constructor
        /// rejects a date that is not in the future, so a past-dated delivery - the case that pins
        /// the horizon clamp - cannot be seeded through it.
        /// </summary>
        private (DeliveryMetricSnapshotRecordingHandler Handler, Mock<IBlackoutPeriodService> BlackoutPeriodService)
            HandlerOverDeliveriesDated(params int[] daysFromToday)
        {
            var deliveries = daysFromToday
                .Select((offset, index) =>
                {
                    var delivery = new Delivery($"Release {index}", DateTime.UtcNow.AddDays(1), upperUnitId: 1);
                    delivery.Reschedule(clock.TodayAsUtcMidnight.AddDays(offset));
                    return delivery;
                })
                .ToList();

            var blackoutPeriodService = NoBlackoutPeriods();

            return (HandlerOver(deliveries, UnitReaderWithoutNames(), blackoutPeriodService), blackoutPeriodService);
        }

        private DeliveryMetricSnapshotRecordingHandler HandlerOver(
            List<Delivery> deliveries, Mock<IUnitReader> unitReader, Mock<IBlackoutPeriodService>? blackoutPeriodService = null)
        {
            blackoutPeriodService ??= NoBlackoutPeriods();

            var deliveryRepository = new Mock<IDeliveryRepository>();
            deliveryRepository
                .Setup(repository => repository.GetRecordableByUpperUnit(It.IsAny<int>()))
                .Returns(new RecordableDeliveries(deliveries));
            deliveryRepository
                .Setup(repository => repository.GetRecordableAboveUpperUnit(It.IsAny<int>()))
                .Returns(new RecordableDeliveries([]));

            var snapshotRepository = new Mock<IDeliveryMetricSnapshotRepository>();
            snapshotRepository
                .Setup(repository => repository.GetOrCreateForDay(It.IsAny<int>(), It.IsAny<DateOnly>()))
                .Returns(new DeliveryMetricSnapshot());

            return new DeliveryMetricSnapshotRecordingHandler(
                deliveryRepository.Object,
                ContentsOfADelivery.ReadFrom(() => deliveries),
                unitReader.Object,
                snapshotRepository.Object,
                new DeliveryMetricValuesProjector(blackoutPeriodService.Object),
                clock,
                Mock.Of<ILogger<DeliveryMetricSnapshotRecordingHandler>>());
        }

        private async Task<RecorderFixture> SeedDeliveryWithKnownCounts()
        {
            var (portfolio, team) = await SeedPortfolioWithTeam();
            var delivery = await SeedDeliveryWithWork(portfolio, team, remainingWork: 6, totalWork: 10);

            return new RecorderFixture
            {
                PortfolioId = portfolio.Id,
                DeliveryId = delivery.Id,
                ExpectedTotalWork = 10,
                ExpectedDoneWork = 4,
            };
        }

        private async Task<RecorderFixture> SeedDeliveryWithTwoFeatures()
        {
            var (portfolio, team) = await SeedPortfolioWithTeam();
            var delivery = await SeedDeliveryWithFeatures(
                portfolio,
                team,
                (remainingWork: 6, totalWork: 10),
                (remainingWork: 3, totalWork: 5));

            return new RecorderFixture
            {
                PortfolioId = portfolio.Id,
                DeliveryId = delivery.Id,
                ExpectedTotalWork = 15,
                ExpectedDoneWork = 6,
            };
        }

        private async Task<RecorderFixture> SeedDeliveryRecordedYesterdayThenReopenedAnItem()
        {
            var (portfolio, team) = await SeedPortfolioWithTeam();
            var delivery = await SeedDeliveryWithWork(portfolio, team, remainingWork: 6, totalWork: 10);

            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.DeliveryMetricSnapshots.Add(new DeliveryMetricSnapshot
            {
                DeliveryId = delivery.Id,
                RecordedDay = clock.Today.AddDays(-1),
                RecordedAt = clock.TodayAsUtcMidnight.AddDays(-1),
                TotalWork = 10,
                DoneWork = 6,
                RemainingWork = 4,
            });
            await dbContext.SaveChangesAsync();

            return new RecorderFixture
            {
                PortfolioId = portfolio.Id,
                DeliveryId = delivery.Id,
                ExpectedTotalWork = 10,
                ExpectedDoneWork = 4,
            };
        }

        private async Task<RecorderFixture> SeedDeliveryWithNotBrokenDownFeature()
        {
            var (portfolio, team) = await SeedPortfolioWithTeam();

            var brokenDownFeature = new Feature([(team, 4, 12)])
            {
                Name = "Broken Down Feature",
                Order = "1",
                IsUsingDefaultFeatureSize = false,
            };

            var extrapolatedFeature = new Feature([(team, 8, 8)])
            {
                Name = "Not Broken Down Feature",
                Order = "2",
                IsUsingDefaultFeatureSize = true,
            };

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Features.Add(brokenDownFeature);
            context.Features.Add(extrapolatedFeature);
            await context.SaveChangesAsync();

            var delivery = new Delivery("Release 1", DateTime.UtcNow.AddDays(30), portfolio.Id);
            delivery.ReplaceFeatures([brokenDownFeature.Id, extrapolatedFeature.Id]);

            var deliveryRepository = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
            deliveryRepository.Add(delivery);
            await deliveryRepository.Save();

            return new RecorderFixture
            {
                PortfolioId = portfolio.Id,
                DeliveryId = delivery.Id,
                ExpectedTotalWork = 20,
                ExpectedDoneWork = 8,
                ExpectedEstimatedItemCount = 8,
            };
        }

        private async Task<RecorderFixture> SeedDeliveryWithForecastedFeature()
        {
            var (portfolio, team) = await SeedPortfolioWithTeam();

            var feature = new Feature([(team, 12, 12)])
            {
                Name = "Forecasted Feature",
                Order = "1",
            };

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Features.Add(feature);
            await context.SaveChangesAsync();

            await StoreTheCompletionOf(scope.ServiceProvider, feature.Id, [SingleOutcomeForecast(team, KnownForecastDays)]);

            var delivery = new Delivery("Release 1", DateTime.UtcNow.AddDays(KnownForecastDays), portfolio.Id);
            delivery.ReplaceFeatures([feature.Id]);

            var deliveryRepository = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
            deliveryRepository.Add(delivery);
            await deliveryRepository.Save();

            return new RecorderFixture
            {
                PortfolioId = portfolio.Id,
                DeliveryId = delivery.Id,
                ExpectedTotalWork = 12,
                ExpectedDoneWork = 0,
                ExpectedLikelihoodPercentage = CertainSingleBucketLikelihood,
                ExpectedWhenDate = clock.TodayAsUtcMidnight.AddDays(KnownForecastDays),
            };
        }

        private async Task<RecorderFixture> SeedDeliveryWithMixedFeatureBreakdown()
        {
            var (portfolio, team) = await SeedPortfolioWithTeam();

            var inProgressFeature = new Feature([(team, 6, 10)])
            {
                Name = "In Progress Feature",
                ReferenceId = "FEAT-1",
                Order = "1",
            };

            var completedFeature = new Feature([(team, 0, 5)])
            {
                Name = "Completed Feature",
                ReferenceId = "FEAT-2",
                Order = "2",
            };

            var emptyFeature = new Feature([(team, 0, 0)])
            {
                Name = "Empty Feature",
                ReferenceId = "FEAT-3",
                Order = "3",
            };

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Features.Add(inProgressFeature);
            context.Features.Add(completedFeature);
            context.Features.Add(emptyFeature);
            await context.SaveChangesAsync();

            await StoreTheCompletionOf(scope.ServiceProvider, inProgressFeature.Id, [SingleOutcomeForecast(team, KnownForecastDays)]);

            var delivery = new Delivery("Release 1", DateTime.UtcNow.AddDays(KnownForecastDays), portfolio.Id);
            delivery.ReplaceFeatures([inProgressFeature.Id, completedFeature.Id, emptyFeature.Id]);

            var deliveryRepository = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
            deliveryRepository.Add(delivery);
            await deliveryRepository.Save();

            return new RecorderFixture
            {
                PortfolioId = portfolio.Id,
                DeliveryId = delivery.Id,
                EmptyFeatureReferenceId = "FEAT-3",
                ExpectedBreakdown =
                [
                    new DeliveryFeatureMetric("FEAT-1", "In Progress Feature", 40.0, CertainSingleBucketLikelihood) { TotalItems = 10, IsUsingDefaultSize = false },
                    new DeliveryFeatureMetric("FEAT-2", "Completed Feature", 100.0, CertainSingleBucketLikelihood) { TotalItems = 5, IsUsingDefaultSize = false },
                ],
            };
        }

        private async Task<RecorderFixture> SeedDeliveryWithNoPlottableFeatures()
        {
            var (portfolio, team) = await SeedPortfolioWithTeam();

            var emptyFeature = new Feature([(team, 0, 0)])
            {
                Name = "Empty Feature",
                ReferenceId = "FEAT-EMPTY",
                Order = "1",
            };

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Features.Add(emptyFeature);
            await context.SaveChangesAsync();

            var delivery = new Delivery("Release 1", DateTime.UtcNow.AddDays(KnownForecastDays), portfolio.Id);
            delivery.ReplaceFeatures([emptyFeature.Id]);

            var deliveryRepository = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
            deliveryRepository.Add(delivery);
            await deliveryRepository.Save();

            return new RecorderFixture
            {
                PortfolioId = portfolio.Id,
                DeliveryId = delivery.Id,
            };
        }

        private async Task<RecorderFixture> SeedDeliveryWithoutUsableForecast()
        {
            var (portfolio, _) = await SeedPortfolioWithTeam();

            var delivery = new Delivery("Release 1", DateTime.UtcNow.AddDays(KnownForecastDays), portfolio.Id);

            var deliveryRepository = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
            deliveryRepository.Add(delivery);
            await deliveryRepository.Save();

            return new RecorderFixture
            {
                PortfolioId = portfolio.Id,
                DeliveryId = delivery.Id,
            };
        }

        // The row has to name its team: the delivery rollup enumerates FROM
        // FeatureWork and LEFT JOINs Forecasts, so a row that names no team covers no contributing
        // pair and the delivery reports "cannot forecast".
        private static WhenForecast SingleOutcomeForecast(Team team, int days)
        {
            var simulationResult = new SimulationResult();
            simulationResult.SimulationResults[days] = SingleBucketTrials;

            return new WhenForecast(simulationResult, DateTime.UtcNow) { TeamId = team.Id };
        }

        private static readonly JsonSerializerOptions WhenDistributionReadOptions = new() { PropertyNameCaseInsensitive = true };

        private static List<WhenDistributionPointDto> DeserializeWhenDistribution(string? whenDistributionJson)
        {
            Assert.That(whenDistributionJson, Is.Not.Null);
            return JsonSerializer.Deserialize<List<WhenDistributionPointDto>>(
                whenDistributionJson!,
                WhenDistributionReadOptions)!;
        }

        private static List<DeliveryFeatureMetric> DeserializeFeatureBreakdown(string? featureBreakdownJson)
        {
            Assert.That(featureBreakdownJson, Is.Not.Null);
            return JsonSerializer.Deserialize<List<DeliveryFeatureMetric>>(
                featureBreakdownJson!,
                WhenDistributionReadOptions)!;
        }

        private async Task HandlePortfolioForecastsUpdated(RecorderFixture fixture)
        {
            var handler = scope.ServiceProvider.GetRequiredService<DeliveryMetricSnapshotRecordingHandler>();
            await handler.HandleAsync(new PortfolioForecastsUpdated(fixture.PortfolioId), CancellationToken.None);
        }

        private async Task<DateTime> DeliveryTargetDate(RecorderFixture fixture)
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var delivery = await dbContext.Deliveries.SingleAsync(d => d.Id == fixture.DeliveryId);
            return delivery.Date;
        }

        private async Task<DateTime> MoveDeliveryTargetDate(RecorderFixture fixture, int daysToAdd)
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var delivery = await dbContext.Deliveries.SingleAsync(d => d.Id == fixture.DeliveryId);
            delivery.Reschedule(delivery.Date.AddDays(daysToAdd));
            await dbContext.SaveChangesAsync();
            return delivery.Date;
        }

        private async Task<SnapshotView> TodaysSnapshot(RecorderFixture fixture)
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var today = clock.Today;
            var snapshot = await dbContext.DeliveryMetricSnapshots
                .SingleAsync(s => s.DeliveryId == fixture.DeliveryId && s.RecordedDay == today);

            return ToView(snapshot);
        }

        private async Task RetireDelivery(RecorderFixture fixture)
        {
            var deliveryRepository = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
            var delivery = deliveryRepository.GetById(fixture.DeliveryId)!;

            delivery.Archive(clock.TodayAsUtcMidnight);
            await deliveryRepository.Save();
        }

        private async Task BringDeliveryBack(RecorderFixture fixture)
        {
            var deliveryRepository = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
            var delivery = deliveryRepository.GetById(fixture.DeliveryId)!;

            delivery.Unarchive();
            await deliveryRepository.Save();
        }

        private async Task<int> SnapshotRowCountFor(int deliveryId)
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            return await dbContext.DeliveryMetricSnapshots.CountAsync(s => s.DeliveryId == deliveryId);
        }

        private async Task<int> TodaysSnapshotRowCount(RecorderFixture fixture)
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var today = clock.Today;
            return await dbContext.DeliveryMetricSnapshots
                .CountAsync(s => s.DeliveryId == fixture.DeliveryId && s.RecordedDay == today);
        }

        private async Task<(SnapshotView Yesterday, SnapshotView Today)> YesterdayAndTodaySnapshots(RecorderFixture fixture)
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var today = clock.Today;
            var yesterday = today.AddDays(-1);

            var yesterdaySnapshot = await dbContext.DeliveryMetricSnapshots
                .SingleAsync(s => s.DeliveryId == fixture.DeliveryId && s.RecordedDay == yesterday);
            var todaySnapshot = await dbContext.DeliveryMetricSnapshots
                .SingleAsync(s => s.DeliveryId == fixture.DeliveryId && s.RecordedDay == today);

            return (ToView(yesterdaySnapshot), ToView(todaySnapshot));
        }

        private static SnapshotView ToView(DeliveryMetricSnapshot snapshot)
            => new()
            {
                TargetDateAtSnapshot = snapshot.TargetDateAtSnapshot,
                TotalWork = snapshot.TotalWork,
                DoneWork = snapshot.DoneWork,
                RemainingWork = snapshot.RemainingWork,
                EstimatedItemCount = snapshot.EstimatedItemCount,
                LikelihoodPercentage = snapshot.LikelihoodPercentage,
                WhenDistributionJson = snapshot.WhenDistributionJson,
                FeatureBreakdownJson = snapshot.FeatureBreakdownJson,
            };

        private async Task<(Portfolio Portfolio, Team Team)> SeedPortfolioWithTeam()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira };

            var team = new Team
            {
                Name = "Test Team",
                StoredOn = workTrackingSystemConnection,
            };

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Teams.Add(team);
            await context.SaveChangesAsync();

            var portfolio = new Portfolio
            {
                Name = "Test Portfolio",
                StoredOn = workTrackingSystemConnection,
            };

            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();

            return (portfolio, team);
        }

        private async Task<Delivery> SeedDeliveryWithWork(Portfolio portfolio, Team team, int remainingWork, int totalWork)
        {
            var feature = new Feature([(team, remainingWork, totalWork)])
            {
                Name = "Feature",
                Order = "1",
            };

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Features.Add(feature);
            await context.SaveChangesAsync();

            var delivery = new Delivery("Release 1", DateTime.UtcNow.AddDays(30), portfolio.Id);
            delivery.ReplaceFeatures([feature.Id]);

            var deliveryRepository = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
            deliveryRepository.Add(delivery);
            await deliveryRepository.Save();

            return delivery;
        }

        private async Task<Delivery> SeedDeliveryWithFeatures(Portfolio portfolio, Team team, params (int remainingWork, int totalWork)[] featureWork)
        {
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var features = featureWork
                .Select((work, index) => new Feature([(team, work.remainingWork, work.totalWork)])
                {
                    Name = $"Feature {index}",
                    Order = index.ToString(),
                })
                .ToList();

            foreach (var feature in features)
            {
                context.Features.Add(feature);
            }
            await context.SaveChangesAsync();

            var delivery = new Delivery("Release 1", DateTime.UtcNow.AddDays(30), portfolio.Id);
            delivery.ReplaceFeatures(features.Select(feature => feature.Id));

            var deliveryRepository = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
            deliveryRepository.Add(delivery);
            await deliveryRepository.Save();

            return delivery;
        }

        private sealed record RecorderFixture
        {
            public int PortfolioId { get; init; }
            public int DeliveryId { get; init; }
            public int ExpectedTotalWork { get; init; }
            public int ExpectedDoneWork { get; init; }
            public int? ExpectedEstimatedItemCount { get; init; }
            public double? ExpectedLikelihoodPercentage { get; init; }
            public DateTime ExpectedWhenDate { get; init; }
            public string EmptyFeatureReferenceId { get; init; } = string.Empty;
            public IReadOnlyList<DeliveryFeatureMetric> ExpectedBreakdown { get; init; } = [];
        }

        private sealed record SnapshotView
        {
            public DateTime? TargetDateAtSnapshot { get; init; }
            public int TotalWork { get; init; }
            public int DoneWork { get; init; }
            public int RemainingWork { get; init; }
            public int? EstimatedItemCount { get; init; }
            public int? ForecastHowMany { get; init; }
            public double? LikelihoodPercentage { get; init; }
            public string? WhenDistributionJson { get; init; }
            public string? FeatureBreakdownJson { get; init; }
        }

        private static async Task StoreTheCompletionOf(IServiceProvider services, int featureId, IEnumerable<WhenForecast> rows)
        {
            var store = services.GetRequiredService<IItemForecastStore>();
            var forecasts = await store.ForecastsToReplace([featureId], CancellationToken.None);
            forecasts[featureId].ReplaceCompletion(rows);
            await store.SaveReplaced(CancellationToken.None);
        }
    }
}
