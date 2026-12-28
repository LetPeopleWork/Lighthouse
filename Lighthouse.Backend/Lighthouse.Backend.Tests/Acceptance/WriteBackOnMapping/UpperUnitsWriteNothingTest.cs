using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.DeliverySources;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.Promises.Application.Policies;
using Lighthouse.Backend.Modules.Promises.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.WriteBackOnMapping
{
    /// <summary>
    /// Only the level right above the Teams writes back to the tracker. A unit on a level higher up holds items with
    /// values to write and stays silent, so it never overwrites a field nobody configured for its level.
    /// </summary>
    [TestFixture]
    public class UpperUnitsWriteNothingTest
    {
        private const int RightAboveTheTeams = 2;

        private const int TwoAboveTheTeams = 3;

        private const int ThreeAboveTheTeams = 4;

        private const int TheConnection = 7;

        private const string DateField = "customfield_ForecastDate";

        private const string SizeField = "customfield_Size";

        private const string Release = "10412";

        private const string RenderedForecast = "rendered forecast";

        private static readonly Team Alpha = new() { Id = 1, Name = "Alpha" };

        private readonly Mock<ILogger<WriteBackTriggerService>> log = new();

        private readonly Mock<IDeliveryForecastPublisher> releasePublisher = new();

        private readonly List<Delivery> deliveries = [];

        private Feature item = null!;

        private ServicePortHarness? harness;

        public enum Pass
        {
            DataUpdate,
            Forecast,
        }

        [SetUp]
        public void SetUp()
        {
            log.Invocations.Clear();
            releasePublisher.Invocations.Clear();
            deliveries.Clear();
            item = AnItemWithAForecast();
        }

        [TearDown]
        public void TearDown() => harness?.Dispose();

        [TestCase(Pass.DataUpdate)]
        [TestCase(Pass.Forecast)]
        public async Task Only_a_unit_on_the_level_right_above_the_Teams_writes_back(Pass pass)
        {
            await AnInstallationWithTwoLevelsAboveThePortfolios();

            var rightAbove = await Resolved(pass, AUnitOnLevel(RightAboveTheTeams));
            var twoAbove = await Resolved(pass, AUnitOnLevel(TwoAboveTheTeams));
            var threeAbove = await Resolved(pass, AUnitOnLevel(ThreeAboveTheTeams));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rightAbove, Is.EqualTo(new[] { TheUpdateOf(pass) }), "WHAT: the level right above the Teams no longer writes what it wrote. WHY: its tracker fields stop being filled. HOW: leave the updates of that level as they were.");
                Assert.That(twoAbove, Is.Empty, "WHAT: a unit on level 3 writes back. WHY: it overwrites a field nobody configured for its level. HOW: resolve nothing unless the unit's level sits right above the Teams.");
                Assert.That(threeAbove, Is.Empty, "WHAT: a unit on level 4 writes back. WHY: it overwrites a field nobody configured for its level. HOW: resolve nothing unless the unit's level sits right above the Teams.");
            }
        }

        [TestCase(Pass.DataUpdate)]
        [TestCase(Pass.Forecast)]
        public async Task Nothing_is_written_back_and_the_refresh_goes_on_when_the_levels_cannot_be_read(Pass pass)
        {
            var unreadable = new Mock<IOrganisationStructureQuery>();
            unreadable.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("the levels cannot be read"));
            harness = AHarness(services => services.AddScoped(_ => unreadable.Object));

            var updates = await Resolved(pass, AUnitOnLevel(RightAboveTheTeams));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(updates, Is.Empty, "WHAT: updates were resolved without knowing the unit's level. WHY: a higher level could overwrite a tracker field. HOW: read the levels inside the resolution's own error handling and resolve nothing when that fails.");
                Assert.That(log.Invocations.Count(entry => entry.Arguments[0] is LogLevel.Error), Is.EqualTo(1), "WHAT: the failure was not logged once as an error. WHY: the fields silently stop updating. HOW: log it where the other resolution failures are logged.");
            }
        }

        [Test]
        public async Task A_unit_two_levels_above_the_Teams_still_publishes_a_Delivery_forecast_to_its_release()
        {
            await AnInstallationWithTwoLevelsAboveThePortfolios();
            var unit = AUnitOnLevel(TwoAboveTheTeams);
            var delivery = ADeliveryThatPublishesItsForecast(unit);
            using var scope = harness!.NewScope();

            // A finished forecast is what sets publishing off, so the scenario starts where the product does.
            var units = Mock.Of<IUnitReader>(reader => reader.FindUpperUnit(unit.Id) == unit);
            var connections = Mock.Of<IConnectionReader>(reader => reader.Find(TheConnection) == AJiraConnection());
            await ActivatorUtilities.CreateInstance<DeliveryForecastPublishingHandler>(scope.ServiceProvider, units, connections, TheStoreOf(unit, delivery))
                .HandleAsync(new PortfolioForecastsUpdated(unit.Id), CancellationToken.None);

            releasePublisher.Verify(
                publisher => publisher.PublishAsync(
                    It.IsAny<WorkTrackingSystemConnection>(),
                    It.Is<DeliveryForecastPublication>(publication => publication.SourceReference == Release && publication.BlockText == RenderedForecast)),
                Times.Once,
                "WHAT: the Delivery's forecast did not reach its release. WHY: publishing is switched on per Delivery and is not a write-back mapping. HOW: leave publishing as it is on every level.");
        }

        private static async Task<IReadOnlyList<WriteBackFieldUpdate>> Answered(object answer)
            => answer is Task<IReadOnlyList<WriteBackFieldUpdate>> later ? await later : (IReadOnlyList<WriteBackFieldUpdate>)answer;

        private async Task<List<(string Item, string Field, string Value)>> Resolved(Pass pass, Portfolio unit)
        {
            using var scope = harness!.NewScope();
            var port = scope.ServiceProvider.GetRequiredService<IWriteBackTriggerService>();
            var connection = AJiraConnection();

            // The data update answers a plain list or a task of one; either way the scenario reads the same updates.
            var updates = pass == Pass.Forecast
                ? await port.ResolveForecastWriteBackForPortfolio(unit, connection, [item])
                : await Answered(port.ResolveFeatureWriteBackForPortfolio(unit, connection, [item]));

            return [.. updates.Select(update => (update.WorkItemId, update.TargetFieldReference, update.Value))];
        }

        private static (string Item, string Field, string Value) TheUpdateOf(Pass pass)
        {
            var fiveDaysFromToday = TestToday.FrozenNow.UtcDateTime.Date.AddDays(5).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            return pass == Pass.Forecast ? ("F-11", DateField, fiveDaysFromToday) : ("F-11", SizeField, "6");
        }

        private async Task AnInstallationWithTwoLevelsAboveThePortfolios()
        {
            harness = AHarness();

            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            foreach (var names in new[] { new LevelNames("Program", "Programs", "Initiative", "Initiatives"), new LevelNames("Area", "Areas", "Theme", "Themes") })
            {
                using var scope = harness.NewScope();
                var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(names);
                Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"the level of {names} must exist before the scenario's step; adding it answered {outcome}");
            }
        }

        private ServicePortHarness AHarness(Action<IServiceCollection>? replace = null)
        {
            var blackouts = new Mock<IBlackoutPeriodService>();
            blackouts.Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);

            releasePublisher.Setup(publisher => publisher.SupportsDeliveryForecastPublishing(It.IsAny<WorkTrackingSystemConnection>())).Returns(true);
            releasePublisher
                .Setup(publisher => publisher.PublishAsync(It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<DeliveryForecastPublication>()))
                .ReturnsAsync(new DeliveryForecastPublishResult.Published());
            var connector = releasePublisher.As<IWorkTrackingConnector>().Object;

            return new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], new QueueThatRunsAtOnce(), new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddScoped(_ => Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddScoped(_ => Mock.Of<IWorkItemRepository>());
                services.AddScoped(_ => Mock.Of<IUnitThroughput>());
                services.AddScoped(_ => Mock.Of<ILeafUnitCreatedItems>());
                services.AddScoped(_ => Mock.Of<ISleRisk>());
                services.AddScoped(_ => blackouts.Object);
                services.AddScoped<IItemForecastReader>(_ => ForecastsArrangedForTheFeatures.AnsweringFrom(() => [item]));
                services.AddSingleton(log.Object);
                services.AddScoped<IWriteBackTriggerService, WriteBackTriggerService>();
                services.AddScoped<WriteBackValueCalculator>();

                services.AddScoped(_ => Mock.Of<IWorkTrackingConnectorFactory>(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()) == connector));
                services.AddScoped(_ => Mock.Of<IDeliveryForecastBlockRenderer>(renderer => renderer.Render(It.IsAny<DeliveryForecastBlock>()) == RenderedForecast));
                services.AddScoped<DeliveryMetricValuesProjector>();
                services.AddScoped(_ => ContentsOfADelivery.ReadFrom(() => deliveries));
                services.AddScoped<IDeliveryForecastPublishingService, DeliveryForecastPublishingService>();

                replace?.Invoke(services);
            });
        }

        private static Portfolio AUnitOnLevel(int level)
        {
            var unit = new Portfolio { Id = level, Name = $"Unit on level {level}", WorkTrackingSystemConnectionId = TheConnection };
            if (level > RightAboveTheTeams)
            {
                unit.PlaceOnUpperLevel(new LevelId(level));
            }

            return unit;
        }

        private static WorkTrackingSystemConnection AJiraConnection()
        {
            var connection = new WorkTrackingSystemConnection { Id = TheConnection, Name = "Jira prod", WorkTrackingSystem = WorkTrackingSystems.Jira };
            var forecast = WriteBackInstallation.Forecast(WriteBackAppliesTo.Portfolio, 1);
            forecast.AdditionalFieldDefinition = new AdditionalFieldDefinition { Id = 1, DisplayName = "Forecast Date", Reference = DateField };
            connection.WriteBackMappingDefinitions.Add(forecast);
            connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
            {
                AppliesTo = WriteBackAppliesTo.Portfolio,
                ValueSource = WriteBackValueSource.FeatureSize,
                AdditionalFieldDefinitionId = 2,
                AdditionalFieldDefinition = new AdditionalFieldDefinition { Id = 2, DisplayName = "Size", Reference = SizeField },
            });

            return connection;
        }

        private static Feature AnItemWithAForecast()
        {
            var feature = new Feature([(Alpha, 3, 6)]) { Id = 11, ReferenceId = "F-11" };
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([
                new WhenForecast(new Dictionary<int, int> { { 5, 9000 }, { 15, 1000 } })
                {
                    TeamId = Alpha.Id,
                    NumberOfItems = 3,
                    HasSufficientData = true,
                },
            ]);

            return feature;
        }

        private static IDeliveryRepository TheStoreOf(Portfolio unit, Delivery delivery)
            => Mock.Of<IDeliveryRepository>(store =>
                store.GetRecordableByUpperUnit(unit.Id) == new RecordableDeliveries(new List<Delivery> { delivery })
                && store.TrySaveRecomputedDeliveries() == Task.FromResult(true));

        private Delivery ADeliveryThatPublishesItsForecast(Portfolio unit)
        {
            var today = TestToday.FrozenNow.UtcDateTime.Date;
            var delivery = new Delivery("2026 Q4", today.AddDays(30), unit.Id) { Id = 4711 };
            delivery.Hold([item]);
            delivery.BindToSource(DeliverySource.Named("jira-release", Release));
            delivery.SyncFromSource(delivery.Name, delivery.Date, delivery.FeatureIds, today);
            delivery.SetForecastPublishing(true);
            deliveries.Add(delivery);

            return delivery;
        }
    }
}
