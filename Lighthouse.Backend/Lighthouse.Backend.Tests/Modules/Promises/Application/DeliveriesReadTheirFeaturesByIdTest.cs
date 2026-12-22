using System.Collections.Concurrent;
using System.Data.Common;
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
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.Promises.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Promises.Application
{
    /// <summary>
    /// Reading Deliveries brings no work of their Features along. Who needs the Features asks for them by id, in as
    /// many database reads for many Deliveries as for one, and reads the same numbers in the same order as before.
    /// Runs on a SQLite database of the test's own, with no web host.
    /// </summary>
    [TestFixture]
    [FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
    public class DeliveriesReadTheirFeaturesByIdTest
    {
        private const int Payments = 1;

        private const int CrewAlpha = 11;

        private const int Checkout = 21;

        private const int Refunds = 22;

        private const int Reporting = 23;

        private const int SpringLaunch = 31;

        private const int AutumnLaunch = 32;

        private static readonly int[] ByAscendingId = [Checkout, Refunds, Reporting];

        private static readonly string[] NamesByAscendingId = ["Checkout", "Refunds", "Reporting"];

        private static readonly DateTime TheEndOfApril = new(2026, 4, 30, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateOnly Yesterday = new(2026, 3, 16);

        private static readonly DateOnly Today = new(2026, 3, 17);

        private static readonly FakeLighthouseClock TodayAtNoon = new(new DateTimeOffset(2026, 3, 17, 12, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc);

        private static readonly TestCaseData[] EveryWayToReadDeliveries =
        [
            AWayToRead("of a Portfolio", deliveries => deliveries.GetByUpperUnit(Payments)),
            AWayToRead("to record or publish", deliveries => deliveries.GetRecordableByUpperUnit(Payments)),
            AWayToRead("one by its id", deliveries => [deliveries.GetById(SpringLaunch)]),
        ];

        private readonly List<ServicePortHarness> harnesses = [];

        [TearDown]
        public void RemoveTheTestsDatabases() => harnesses.ForEach(harness => harness.Dispose());

        // ---- What is read ----

        [TestCaseSource(nameof(EveryWayToReadDeliveries))]
        public async Task ReadingDeliveriesLoadsNoneOfTheWorkOfTheirFeatures(Func<IDeliveryRepository, IEnumerable<Delivery?>> read)
        {
            var harness = await APortfolioWhoseDeliveryHoldsThreeFeatures();

            var loaded = await LoadedWhile(harness, () => WhenDeliveriesAreRead(harness, read));

            AssertDeliveriesWereLoadedButNoWork(loaded);
        }

        [Test]
        public async Task ShowingAPortfolioWhoseDeliveriesAreAllArchivedLoadsNoneOfTheWorkOfTheirFeatures()
        {
            var harness = await APortfolioWhoseDeliveryHoldsThreeFeatures();
            await WhenTheDeliveryIsArchived(harness, SpringLaunch);
            await WhenTheDeliveryIsArchived(harness, AutumnLaunch);

            var loaded = await LoadedWhile(harness, () => TheScreenOf(harness));

            AssertDeliveriesWereLoadedButNoWork(loaded);
        }

        // ---- How often the database is asked ----

        [Test]
        public async Task ShowingFiveDeliveriesWithThirtyFeaturesTakesAsManyDatabaseStatementsAsShowingOneWithTwo()
        {
            var oneWithTwo = await APortfolioOf(deliveries: 1, featuresOfEach: 2);
            var fiveWithThirty = await APortfolioOf(deliveries: 5, featuresOfEach: 6);

            var statementsForOne = await StatementsWhile(oneWithTwo, () => TheScreenOf(oneWithTwo));
            var statementsForFive = await StatementsWhile(fiveWithThirty, () => TheScreenOf(fiveWithThirty));

            AssertTheSameNumber(statementsForOne, statementsForFive);
        }

        [Test]
        public async Task RecordingFiveDeliveriesWithThirtyFeaturesReadsDeliveriesFeaturesAndForecastsAsOftenAsRecordingOneWithTwo()
        {
            var oneWithTwo = await APortfolioOf(deliveries: 1, featuresOfEach: 2);
            var fiveWithThirty = await APortfolioOf(deliveries: 5, featuresOfEach: 6);

            var statementsForOne = await StatementsWhile(oneWithTwo, () => WhenTheDayIsRecorded(oneWithTwo));
            var statementsForFive = await StatementsWhile(fiveWithThirty, () => WhenTheDayIsRecorded(fiveWithThirty));

            AssertTheDayWasRecordedFor(fiveWithThirty, deliveries: 5);
            AssertTheSameNumber(OnesThatReadWhatToRecord(statementsForOne), OnesThatReadWhatToRecord(statementsForFive));
        }

        // ---- What comes back ----

        [Test]
        public async Task ShowingADeliveryListsItsFeatureIdsAscendingThoughTheirRankIsTheOpposite()
        {
            var harness = await APortfolioWhoseDeliveryHoldsThreeFeatures();

            var shown = await TheDeliveryShown(harness, SpringLaunch);

            Assert.That(shown.Features, Is.EqualTo(ByAscendingId),
                "The Deliveries of a Portfolio list their Features in another order than before. "
                + "A screen shows them as they come. Read them by ascending id, not by rank.");
        }

        [Test]
        public async Task ArchivingADeliveryKeepsItsFeaturesByAscendingIdThoughTheirRankIsTheOpposite()
        {
            var harness = await APortfolioWhoseDeliveryHoldsThreeFeatures();

            await WhenTheDeliveryIsArchived(harness, SpringLaunch);

            Assert.That(await TheFeaturesKeptOfTheArchivedDelivery(harness), Is.EqualTo(NamesByAscendingId),
                "An archived Delivery keeps its Features in another order than before, or loses some. "
                + "What it keeps is never worked out again. Read them by ascending id, not by rank.");
        }

        [Test]
        public async Task ADeliveryStillCountsTheWorkOfAFeatureThatLeftThePortfolioOnTheScreenAndInTheRecordedDay()
        {
            var harness = await APortfolioWhoseDeliveryHoldsThreeFeatures();

            await WhenTheDayIsRecorded(harness);

            var shown = await TheDeliveryShown(harness, SpringLaunch);
            var recorded = RecordedToday(harness).Single(day => day.DeliveryId == SpringLaunch);
            AssertTenOfTwentyFiveAreLeft("on the screen", shown.RemainingWork, shown.TotalWork);
            AssertTenOfTwentyFiveAreLeft("in the recorded day", recorded.RemainingWork, recorded.TotalWork);
        }

        [Test]
        public async Task ADeliveryWithoutFeaturesIsStillShownAndRecordedWithNoWork()
        {
            var harness = await APortfolioWhoseDeliveryHoldsThreeFeatures();

            await WhenTheDayIsRecorded(harness);

            var shown = await TheDeliveryShown(harness, AutumnLaunch);
            using (Assert.EnterMultipleScope())
            {
                Assert.That((shown.Features.Count, shown.TotalWork), Is.EqualTo((0, 0)),
                    "A Delivery without Features is shown with a Feature or with work. It must be shown with neither.");
                Assert.That(RecordedToday(harness).Select(day => (day.DeliveryId, day.TotalWork)), Does.Contain((AutumnLaunch, 0)),
                    "A Delivery without Features was not recorded with no work. It must not stop the day from being recorded.");
            }
        }

        [Test]
        public async Task RecordingTodayLeavesEveryColumnOfYesterdaysRecordedDayAsItWas()
        {
            var harness = await APortfolioWhoseDeliveryHoldsThreeFeatures();
            await GivenADayRecordedYesterday(harness);
            var before = await EveryColumnRecorded(harness, Yesterday);

            await WhenTheDayIsRecorded(harness);

            var after = await EveryColumnRecorded(harness, Yesterday);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(RecordedToday(harness).Select(day => day.DeliveryId), Does.Contain(SpringLaunch), "Today was not recorded, so this check proves nothing.");
                Assert.That(before, Is.Not.Empty, "Nothing was recorded yesterday, so this check proves nothing.");
                Assert.That(after, Is.EqualTo(before),
                    "Recording today changed what was recorded yesterday. The past of a Delivery never changes. Write only to the row of today.");
            }
        }

        // ---- The state a test starts from ----

        /// <summary>
        /// Crew Alpha works on three Features whose ranks run against their ids. Refunds has left the Portfolio. Spring
        /// Launch holds all three, Autumn Launch holds none.
        /// </summary>
        private async Task<ServicePortHarness> APortfolioWhoseDeliveryHoldsThreeFeatures()
        {
            var harness = NewHarness();
            var connection = await UnitPorts.AConnection(harness);
            var alpha = UnitPorts.ATeam(CrewAlpha, "Crew Alpha", connection);
            var payments = UnitPorts.APortfolio(Payments, "Payments", connection);
            var checkout = new Feature([(alpha, 3, 10)]) { Id = Checkout, Name = "Checkout", ReferenceId = "F-21", Order = "3" };
            var refunds = new Feature([(alpha, 2, 6)]) { Id = Refunds, Name = "Refunds", ReferenceId = "F-22", Order = "2" };
            var reporting = new Feature([(alpha, 5, 9)]) { Id = Reporting, Name = "Reporting", ReferenceId = "F-23", Order = "1" };
            checkout.UpperUnits.Add(payments);
            reporting.UpperUnits.Add(payments);

            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.Add(alpha);
                context.Portfolios.Add(payments);
                context.Features.AddRange(checkout, refunds, reporting);
                context.Deliveries.AddRange(
                    new Delivery("Spring Launch", TheEndOfApril, Payments) { Id = SpringLaunch },
                    new Delivery("Autumn Launch", TheEndOfApril, Payments) { Id = AutumnLaunch });
            });
            await UnitPorts.Stored(harness, context =>
            {
                PutInto(context, SpringLaunch, Reporting);
                PutInto(context, SpringLaunch, Refunds);
                PutInto(context, SpringLaunch, Checkout);
            });

            return harness;
        }

        private async Task<ServicePortHarness> APortfolioOf(int deliveries, int featuresOfEach)
        {
            var harness = NewHarness();
            var connection = await UnitPorts.AConnection(harness);
            var alpha = UnitPorts.ATeam(CrewAlpha, "Crew Alpha", connection);
            var features = Enumerable.Range(1, deliveries * featuresOfEach).ToList();

            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.Add(alpha);
                context.Portfolios.Add(UnitPorts.APortfolio(Payments, "Payments", connection));
                context.Features.AddRange(features.Select(feature =>
                    new Feature([(alpha, 1, 2)]) { Id = feature, Name = $"Feature {feature}", ReferenceId = $"F-{feature}", Order = $"{feature}" }));
                context.Deliveries.AddRange(Enumerable.Range(1, deliveries).Select(delivery =>
                    new Delivery($"Delivery {delivery}", TheEndOfApril, Payments) { Id = delivery }));
            });
            await UnitPorts.Stored(harness, context => features.ForEach(feature =>
            {
                PutInto(context, ((feature - 1) / featuresOfEach) + 1, feature);
                context.Set<WhenForecast>().Add(
                    new WhenForecast(new Dictionary<int, int> { [10] = 100 }) { FeatureId = feature, TeamId = CrewAlpha, HasSufficientData = true });
            }));

            return harness;
        }

        private static Task GivenADayRecordedYesterday(ServicePortHarness harness)
            => UnitPorts.Stored(harness, context => context.DeliveryMetricSnapshots.Add(new DeliveryMetricSnapshot
            {
                DeliveryId = SpringLaunch,
                RecordedDay = Yesterday,
                RecordedAt = Yesterday.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                TargetDateAtSnapshot = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
                TotalWork = 99,
                DoneWork = 1,
                RemainingWork = 98,
                EstimatedItemCount = 7,
                LikelihoodPercentage = 12.5,
                WhenDistributionJson = "[]",
                FeatureBreakdownJson = """[{"FeatureReferenceId":"F-20","Name":"Invoices"}]""",
            }));

        private static void PutInto(LighthouseAppContext context, int deliveryId, int featureId)
            => context.Database.ExecuteSql($"INSERT INTO DeliveryFeature (DeliveryId, FeaturesId) VALUES ({deliveryId}, {featureId})");

        private ServicePortHarness NewHarness()
        {
            var harness = UnitPorts.NewHarness(RegisterWhatShowsRecordsAndArchivesDeliveries);
            harnesses.Add(harness);

            return harness;
        }

        private static void RegisterWhatShowsRecordsAndArchivesDeliveries(IServiceCollection services)
        {
            services.AddForecasting();
            services.AddWorkItems();
            services.AddPromises();
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<DeliveryMetricSnapshotRecordingHandler>();
            services.AddSingleton<ILighthouseClock>(TodayAtNoon);
            services.AddSingleton(Mock.Of<IBlackoutPeriodService>(service =>
                service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()) == Array.Empty<BlackoutPeriod>()));
            services.AddSingleton(Mock.Of<ILicenseService>(license => license.CanUsePremiumFeatures()));
            services.AddSingleton(SomebodyWhoMayDoAnything());

            // Showing, recording and archiving ask these nothing.
            services.AddSingleton(Mock.Of<IDeliveryRuleService>());
            services.AddSingleton(Mock.Of<IDeliverySourceResolver>());
            services.AddSingleton(Mock.Of<IFeatureRepository>());

            var statements = new StatementsSent();
            services.AddSingleton(statements);
            services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(statements));
            CapturedMaterialisations.CountInto(services, new CapturedMaterialisations());
        }

        private static IRbacAdministrationService SomebodyWhoMayDoAnything()
        {
            var access = new Mock<IRbacAdministrationService>();
            access.Setup(service => service.CanSatisfyRequirementAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<RbacGuardRequirement>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            return access.Object;
        }

        // ---- What is done ----

        // The container builds the controller, so what the controller asks for may change without these tests.
        private static async Task<PortfolioDeliveriesDto> TheScreenOf(ServicePortHarness harness)
        {
            using var scope = harness.NewScope();
            var answer = await ActivatorUtilities.CreateInstance<DeliveriesController>(scope.ServiceProvider, OpenToTheReader.EveryUnitOf(scope.ServiceProvider)).GetByUpperUnit(Payments);

            return (PortfolioDeliveriesDto)((OkObjectResult)answer).Value!;
        }

        private static async Task<DeliveryWithLikelihoodDto> TheDeliveryShown(ServicePortHarness harness, int deliveryId)
            => (await TheScreenOf(harness)).Active.Single(delivery => delivery.Id == deliveryId);

        private static async Task<List<string>> TheFeaturesKeptOfTheArchivedDelivery(ServicePortHarness harness)
            => [.. (await TheScreenOf(harness)).Archived.Single().FeatureBreakdown.Select(feature => feature.Name)];

        private static async Task WhenTheDeliveryIsArchived(ServicePortHarness harness, int deliveryId)
        {
            using var scope = harness.NewScope();
            var answer = await ActivatorUtilities.CreateInstance<DeliveriesController>(scope.ServiceProvider, OpenToTheReader.EveryUnitOf(scope.ServiceProvider)).ArchiveDelivery(deliveryId, null);

            Assert.That(answer, Is.InstanceOf<OkResult>(), "The Delivery could not be archived, so this check proves nothing.");
        }

        private static async Task WhenTheDayIsRecorded(ServicePortHarness harness)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<DeliveryMetricSnapshotRecordingHandler>()
                .HandleAsync(new PortfolioForecastsUpdated(Payments), CancellationToken.None);
        }

        private static Task WhenDeliveriesAreRead(ServicePortHarness harness, Func<IDeliveryRepository, IEnumerable<Delivery?>> read)
        {
            using var scope = harness.NewScope();
            _ = read(scope.ServiceProvider.GetRequiredService<IDeliveryRepository>()).ToList();

            return Task.CompletedTask;
        }

        private static TestCaseData AWayToRead(string what, Func<IDeliveryRepository, IEnumerable<Delivery?>> read)
            => new TestCaseData(read).SetArgDisplayNames(what);

        // ---- What is observed ----

        private static async Task<CapturedMaterialisations> LoadedWhile(ServicePortHarness harness, Func<Task> step)
        {
            using var scope = harness.NewScope();
            var loaded = scope.ServiceProvider.GetRequiredService<CapturedMaterialisations>();
            loaded.StartListening();
            await step();
            loaded.StopListening();

            return loaded;
        }

        private static async Task<IReadOnlyList<string>> StatementsWhile(ServicePortHarness harness, Func<Task> step)
        {
            using var scope = harness.NewScope();
            var statements = scope.ServiceProvider.GetRequiredService<StatementsSent>();
            statements.Clear();
            await step();

            return statements.Texts;
        }

        // The row a day is recorded in is looked up and written once per Delivery, which is not what is counted here.
        private static List<string> OnesThatReadWhatToRecord(IEnumerable<string> statements)
            => [.. statements.Where(statement => !statement.Contains("\"DeliveryMetricSnapshots\"", StringComparison.Ordinal))];

        private static List<DeliveryMetricSnapshot> RecordedToday(ServicePortHarness harness)
        {
            using var scope = harness.NewScope();

            return [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().DeliveryMetricSnapshots
                .AsNoTracking()
                .Where(recorded => recorded.RecordedDay == Today)];
        }

        private static async Task<List<string>> EveryColumnRecorded(ServicePortHarness harness, DateOnly day)
        {
            using var scope = harness.NewScope();
            var connection = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.GetDbConnection();
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"SELECT * FROM DeliveryMetricSnapshots WHERE RecordedDay = '{day:yyyy-MM-dd}'";
            await using var reader = await command.ExecuteReaderAsync();

            var columns = new List<string>();
            while (await reader.ReadAsync())
            {
                columns.AddRange(Enumerable.Range(0, reader.FieldCount).Select(column => $"{reader.GetName(column)} = {reader.GetValue(column)}"));
            }

            return columns;
        }

        private static void AssertDeliveriesWereLoadedButNoWork(CapturedMaterialisations loaded)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(loaded.Of<Delivery>(), Is.Positive, "No Delivery was read, so this check proves nothing.");
                Assert.That(loaded.Of<FeatureWork>(), Is.Zero,
                    $"Reading Deliveries also loaded the work of their Features ({loaded.Describe()}). "
                    + "Nobody who reads a Delivery needs it. Leave the work out and let who needs it ask Work Items for the Features by id.");
            }
        }

        private static void AssertTheDayWasRecordedFor(ServicePortHarness harness, int deliveries)
            => Assert.That(RecordedToday(harness), Has.Count.EqualTo(deliveries), "The day was not recorded for every Delivery, so this check proves nothing.");

        private static void AssertTheSameNumber(IReadOnlyList<string> forOne, IReadOnlyList<string> forFive)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(forOne, Is.Not.Empty, "No statement was seen, so this check proves nothing.");
                Assert.That(forFive, Has.Count.EqualTo(forOne.Count),
                    "Five Deliveries take another number of database statements than one, so the number grows with the Deliveries or their Features. "
                    + $"Ask once for all of them. The statements for five:\n{string.Join("\n\n", forFive)}\n");
            }
        }

        private static void AssertTenOfTwentyFiveAreLeft(string where, int left, int total)
            => Assert.That((left, total), Is.EqualTo((10, 25)),
                $"The work of the Delivery {where} is not that of all the Features it holds. "
                + "A Feature that left the Portfolio still belongs to the Delivery. Read its Features by the ids it holds, not from the Portfolio.");

        private sealed class StatementsSent : DbCommandInterceptor
        {
            private readonly ConcurrentQueue<string> texts = new();

            public IReadOnlyList<string> Texts => [.. texts];

            public void Clear() => texts.Clear();

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                texts.Enqueue(command.CommandText);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
                DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                texts.Enqueue(command.CommandText);
                return ValueTask.FromResult(result);
            }
        }
    }
}
