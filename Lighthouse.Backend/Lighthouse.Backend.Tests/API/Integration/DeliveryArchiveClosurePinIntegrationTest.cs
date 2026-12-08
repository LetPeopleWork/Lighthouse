using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.Promises.Application.Policies;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using NUnit.Framework;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.API.Integration
{
    [TestFixture]
    public class DeliveryArchiveClosurePinIntegrationTest : IntegrationFixture
    {
        private const int TotalWorkItems = 10;
        private const int RemainingWorkItems = 3;

        private TestWebApplicationFactory<Program> rootFactory = null!;
        private WebApplicationFactory<Program> factory = null!;
        private HttpClient client = null!;
        private Mock<ILicenseService> licenseServiceMock = null!;

        // The memo keeps notes per owner id for as long as the host lives, and every test's fresh
        // database numbers its owners from one again, so each test hands back the owners it seeded.
        private readonly List<(int OwnerId, OwnerType OwnerType)> ownersSeeded = [];

        [OneTimeSetUp]
        public void StartTheHost()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.OneTimeSetUp);

            rootFactory = new TestWebApplicationFactory<Program>();

            licenseServiceMock = new Mock<ILicenseService>();

            factory = rootFactory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<ILicenseService>();
                    services.AddScoped(_ => licenseServiceMock.Object);
                });
            });
        }

        [SetUp]
        public void Init()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.SetUp);

            ownersSeeded.Clear();
            licenseServiceMock.Reset();
            licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(true);

            rootFactory.Clock.Reset();
            rootFactory.UseFreshDatabase();
            factory.ForgetTheCachedMetrics();

            client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.Database.EnsureDeleted();
            dbContext.Database.EnsureCreated();
        }

        [TearDown]
        public async Task LeaveTheHostIdle()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.TearDown);

            try
            {
                await SharedHostTearDown.LeaveTheHostIdleOrFail(factory.Services);
            }
            finally
            {
                await SharedHostCleanup.ForgetOwners(factory.Services, ownersSeeded);

                using (var scope = factory.Services.CreateScope())
                {
                    await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.EnsureDeletedAsync();
                }

                client.Dispose();
            }
        }

        [OneTimeTearDown]
        public void StopTheHost()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.OneTimeTearDown);

            factory?.Dispose();
            rootFactory?.Dispose();
        }

        [Test]
        public async Task Archive_WhenNoSnapshotWasEverRecorded_PinsOneCompleteRecord()
        {
            var deliveryId = await SeedDeliveryWithForecastableWork();

            var response = await Archive(deliveryId, null);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());

            var pins = await ClosureRecordsFor(deliveryId);
            var pin = pins.Single();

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
            var deliveryId = await SeedDeliveryWithForecastableWork();

            await EnsureOk(Archive(deliveryId, null));
            await EnsureOk(Unarchive(deliveryId, null));
            await EnsureOk(Archive(deliveryId, null));

            Assert.That(await ClosureRecordsFor(deliveryId), Has.Count.EqualTo(1));
        }

        [Test]
        public async Task Unarchive_PutsTheDeliveryBackOnTheActiveListAndLeavesThePin()
        {
            var deliveryId = await SeedDeliveryWithForecastableWork();
            await EnsureOk(Archive(deliveryId, null));

            await EnsureOk(Unarchive(deliveryId, null));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await ArchivedOnFor(deliveryId), Is.Null);
                Assert.That(await ClosureRecordsFor(deliveryId), Has.Count.EqualTo(1));
            }
        }

        [Test]
        public async Task ArchiveUnarchiveArchive_WithAFeatureAddedInBetween_KeepsTheNewerRecordAndOnlyThat()
        {
            var deliveryId = await SeedDeliveryWithForecastableWork();
            await EnsureOk(Archive(deliveryId, null));
            var workAtFirstClosure = (await ClosureRecordsFor(deliveryId)).Single().TotalWork;

            await EnsureOk(Unarchive(deliveryId, null));
            await AddAnotherFeatureToThePortfolio();
            await EnsureOk(GiveTheDeliveryEveryFeatureInThePortfolio(deliveryId));
            await EnsureOk(Archive(deliveryId, null));

            var pins = await ClosureRecordsFor(deliveryId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(pins, Has.Count.EqualTo(1));
                Assert.That(pins.Single().TotalWork, Is.EqualTo(workAtFirstClosure * 2));
                Assert.That(pins.Single().FeatureBreakdownJson, Does.Contain("Reporting"));
            }
        }

        /// <summary>
        /// One row per Delivery is what makes two competing records impossible, rather than a rule
        /// somewhere that says to overwrite. Asserted rather than assumed, because a later migration
        /// that widened the key would leave every other test here still passing.
        /// </summary>
        [Test]
        public async Task ASecondRecordForTheSameDelivery_CannotBeStoredAtAll()
        {
            var deliveryId = await SeedDeliveryWithForecastableWork();
            await EnsureOk(Archive(deliveryId, null));

            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.DeliveryClosureRecords.Add(new DeliveryClosureRecord { DeliveryId = deliveryId, ArchivedOn = Today });

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        [Test]
        public async Task MetricsHistory_ArchivedDelivery_StaysReadableAndStopsOnTheDayItClosed()
        {
            var deliveryId = await SeedDeliveryWithForecastableWork();
            await RecordDaysOfHistory(deliveryId, days: 11);
            await EnsureOk(Archive(deliveryId, null));

            var atClosure = await MetricsHistoryPointDates(deliveryId);

            for (var refresh = 0; refresh < 3; refresh++)
            {
                await RefreshThePortfolioHolding(deliveryId);
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(atClosure, Has.Count.EqualTo(11));
                Assert.That(atClosure[^1], Is.EqualTo(Today));
                Assert.That(await MetricsHistoryPointDates(deliveryId), Is.EqualTo(atClosure));
            }
        }

        [Test]
        public async Task Archive_ADeliveryThatIsAlreadyArchived_IsRefusedAsAConflict()
        {
            var deliveryId = await SeedDeliveryWithForecastableWork();
            await EnsureOk(Archive(deliveryId, null));

            var response = await Archive(deliveryId, null);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict), await response.Content.ReadAsStringAsync());
        }

        [Test]
        public async Task Archive_WithoutAPremiumLicense_IsRefused()
        {
            var deliveryId = await SeedDeliveryWithForecastableWork();
            licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(false);

            var response = await Archive(deliveryId, null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(await ClosureRecordsFor(deliveryId), Is.Empty);
            }
        }

        [Test]
        public async Task Archive_CarryingATokenAnEditHasAlreadySuperseded_IsRefusedAsAConflict()
        {
            var deliveryId = await SeedDeliveryWithForecastableWork();
            var portfolioId = await PortfolioIdFor(deliveryId);
            var staleToken = await ConcurrencyTokenFor(portfolioId, deliveryId);

            await EnsureOk(RenameDelivery(deliveryId, "Renamed By Somebody Else", staleToken));

            var response = await Archive(deliveryId, staleToken);
            var body = await response.Content.ReadAsStringAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict), body);
                Assert.That(body, Does.Contain(ConcurrencyTokenTestHelpers.ConcurrencyConflictCode));
                Assert.That(await ArchivedOnFor(deliveryId), Is.Null);
            }
        }

        [Test]
        public async Task Delete_AnArchivedDelivery_StillRemovesItAndTakesThePinWithIt()
        {
            var deliveryId = await SeedDeliveryWithForecastableWork();
            await EnsureOk(Archive(deliveryId, null));

            var response = await client.DeleteAsync($"/api/latest/deliveries/{deliveryId}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(await ClosureRecordsFor(deliveryId), Is.Empty);
            }
        }

        private DateTime Today
        {
            get
            {
                using var scope = factory.Services.CreateScope();
                return scope.ServiceProvider.GetRequiredService<ILighthouseClock>().TodayAsUtcMidnight;
            }
        }

        private static async Task EnsureOk(Task<HttpResponseMessage> call)
        {
            var response = await call;
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
        }

        private Task<HttpResponseMessage> Archive(int deliveryId, Guid? concurrencyToken)
        {
            return client.PostAsync(
                $"/api/latest/deliveries/{deliveryId}/archive",
                JsonContent.Create(new ArchiveDeliveryRequest { ConcurrencyToken = concurrencyToken }));
        }

        private Task<HttpResponseMessage> Unarchive(int deliveryId, Guid? concurrencyToken)
        {
            return client.PostAsync(
                $"/api/latest/deliveries/{deliveryId}/unarchive",
                JsonContent.Create(new ArchiveDeliveryRequest { ConcurrencyToken = concurrencyToken }));
        }

        private async Task<HttpResponseMessage> RenameDelivery(int deliveryId, string name, Guid concurrencyToken)
        {
            var featureIds = await FeatureIds();

            var request = new UpdateDeliveryRequest
            {
                Name = name,
                Date = Today.AddDays(30),
                FeatureIds = featureIds,
                SelectionMode = DeliverySelectionMode.Manual,
                ConcurrencyToken = concurrencyToken,
            };

            return await client.PutAsync($"/api/latest/deliveries/{deliveryId}", JsonContent.Create(request));
        }

        private async Task<Guid> ConcurrencyTokenFor(int portfolioId, int deliveryId)
        {
            var response = await client.GetAsync($"/api/latest/deliveries/portfolio/{portfolioId}");
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), body);

            var delivery = JsonNode.Parse(body)!["active"]!.AsArray()
                .Single(node => node!["id"]!.GetValue<int>() == deliveryId)!
                .AsObject();

            return ConcurrencyTokenTestHelpers.GetToken(delivery);
        }

        private async Task<int> SeedDeliveryWithForecastableWork()
        {
            var portfolioId = await SeedPortfolioWithOneForecastableFeature();
            var featureIds = await FeatureIds();

            var request = new UpdateDeliveryRequest
            {
                Name = "Q3 Launch",
                Date = Today.AddDays(30),
                FeatureIds = featureIds,
                SelectionMode = DeliverySelectionMode.Manual,
            };

            var response = await client.PostAsync(
                $"/api/latest/deliveries/portfolio/{portfolioId}", JsonContent.Create(request));
            response.EnsureSuccessStatusCode();

            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            return await context.Deliveries.Select(delivery => delivery.Id).SingleAsync();
        }

        private async Task<int> SeedPortfolioWithOneForecastableFeature()
        {
            using var scope = factory.Services.CreateScope();
            var provider = scope.ServiceProvider;

            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira };
            var team = new Team { Name = "Team Alpha", WorkTrackingSystemConnection = connection };

            var teamRepository = provider.GetRequiredService<IRepository<Team>>();
            teamRepository.Add(team);
            await teamRepository.Save();

            var feature = new Feature([(team, RemainingWorkItems, TotalWorkItems)]) { Name = "Checkout", Order = "11" };
            var simulation = new SimulationResult();
            simulation.SimulationResults[10] = 9000;
            simulation.SimulationResults[20] = 1000;
            WhenForecast[] featureCompletion = [new WhenForecast(simulation, DateTime.UtcNow) { HasSufficientData = true, TeamId = team.Id }];

            var portfolio = new Portfolio { Name = "Test Portfolio", WorkTrackingSystemConnection = connection };
            feature.IsHeldBy(portfolio);
            provider.GetRequiredService<LighthouseAppContext>().Features.AddRange(feature);

            var portfolioRepository = provider.GetRequiredService<IRepository<Portfolio>>();
            portfolioRepository.Add(portfolio);
            await portfolioRepository.Save();
            await StoreTheCompletionOf(provider, feature.Id, featureCompletion);

            ownersSeeded.Add((portfolio.Id, OwnerType.Portfolio));

            return portfolio.Id;
        }

        private async Task<List<int>> FeatureIds()
        {
            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            return await context.Features.Select(feature => feature.Id).ToListAsync();
        }

        private async Task<int> PortfolioIdFor(int deliveryId)
        {
            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            return await context.Deliveries
                .Where(delivery => delivery.Id == deliveryId)
                .Select(delivery => delivery.PortfolioId)
                .SingleAsync();
        }

        private async Task<DateTime?> ArchivedOnFor(int deliveryId)
        {
            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            return await context.Deliveries
                .Where(delivery => delivery.Id == deliveryId)
                .Select(delivery => delivery.ArchivedOn)
                .SingleAsync();
        }

        private async Task AddAnotherFeatureToThePortfolio()
        {
            using var scope = factory.Services.CreateScope();
            var portfolioRepository = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();

            var portfolio = portfolioRepository.GetAll().Single();
            var teamId = scope.ServiceProvider.GetRequiredService<IFeatureListReader>().FeaturesOfPortfolio(portfolio.Id).SelectMany(feature => feature.FeatureWork).Select(work => work.TeamId).First();
            var team = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.Single(candidate => candidate.Id == teamId);

            var arrival = new Feature([(team, RemainingWorkItems, TotalWorkItems)]) { Name = "Reporting", ReferenceId = "FTR-2", Order = "12" };
            var simulation = new SimulationResult();
            simulation.SimulationResults[10] = 9000;
            simulation.SimulationResults[20] = 1000;
            WhenForecast[] arrivalCompletion = [new WhenForecast(simulation, DateTime.UtcNow) { HasSufficientData = true, TeamId = team.Id }];

            arrival.IsHeldBy(portfolio);
            scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features.AddRange(arrival);
            await portfolioRepository.Save();
            await StoreTheCompletionOf(scope.ServiceProvider, arrival.Id, arrivalCompletion);
        }

        private async Task<HttpResponseMessage> GiveTheDeliveryEveryFeatureInThePortfolio(int deliveryId)
        {
            return await client.PutAsync(
                $"/api/latest/deliveries/{deliveryId}",
                JsonContent.Create(new UpdateDeliveryRequest
                {
                    Name = "Q3 Launch",
                    Date = Today.AddDays(30),
                    FeatureIds = await FeatureIds(),
                    SelectionMode = DeliverySelectionMode.Manual,
                }));
        }

        private async Task RecordDaysOfHistory(int deliveryId, int days)
        {
            using var scope = factory.Services.CreateScope();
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

        private async Task RefreshThePortfolioHolding(int deliveryId)
        {
            using var scope = factory.Services.CreateScope();
            // Asked for by name. More than one handler listens for a finished forecast now, and asking
            // for "the" handler hands back whichever was registered last - so this fixture would quietly
            // start exercising a different one and report that nothing was recorded.
            var handler = scope.ServiceProvider
                .GetServices<IDomainEventHandler<PortfolioForecastsUpdated>>()
                .OfType<DeliveryMetricSnapshotRecordingHandler>()
                .Single();

            await handler.HandleAsync(new PortfolioForecastsUpdated(await PortfolioIdFor(deliveryId)), CancellationToken.None);
        }

        private async Task<List<DateTime>> MetricsHistoryPointDates(int deliveryId)
        {
            var response = await client.GetAsync($"/api/latest/deliveries/{deliveryId}/metrics-history");
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), body);

            return [.. JsonNode.Parse(body)!["points"]!.AsArray().Select(point => point!["date"]!.GetValue<DateTime>())];
        }

        private async Task<List<DeliveryClosureRecord>> ClosureRecordsFor(int deliveryId)
        {
            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            return await context.DeliveryClosureRecords
                .Where(record => record.DeliveryId == deliveryId)
                .ToListAsync();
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
