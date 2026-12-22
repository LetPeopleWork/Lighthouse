using System.Data.Common;
using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.WorkItems
{
    /// <summary>
    /// A Feature's child items show each item's estimate, also when its Team inherits the estimation field from the
    /// connection; a Team with its own field or none shows what it did before, and the connection is read once per Team.
    /// </summary>
    [TestFixture]
    public class FeatureChildItemsShowTheInheritedEstimateTest
    {
        private const int ConnectionsField = 1001;

        private const int TheTeamsOwnField = 1002;

        private const string InheritingTeamsItem = "WI-1";

        private const string OwnFieldTeamsItem = "WI-2";

        private const string NoFieldTeamsItem = "WI-3";

        private const string FeatureReference = "FTR-1";

        private const string FeatureOfSixItemsReference = "FTR-2";

        private static readonly EstimationBundle ConnectionsEstimation = new(ConnectionsField, "Story Points", false, []);

        private static readonly EstimationBundle TheTeamsOwnEstimation = new(TheTeamsOwnField, "Hours", false, []);

        private ServicePortHarness harness = null!;

        private ReadsOfTheConnectionTable connectionReads = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            connectionReads = new ReadsOfTheConnectionTable();
            harness = new ServicePortHarness(services => services.AddDbContext<LighthouseAppContext>(options => options.AddInterceptors(connectionReads)));
        }

        [TearDown]
        public void DisposeTheDatabase() => harness.Dispose();

        [Test]
        public async Task ShowTheConnectionsEstimateOnAnItemOfATeamThatInheritsIt()
        {
            GivenThreeTeamsOnOneConnectionEachWithAnItemUnderTheFeature();

            var items = await WhenTheChildItemsOfTheFeatureAreOpened(FeatureReference);

            Assert.That(
                items[InheritingTeamsItem].Estimate,
                Is.EqualTo(new WorkItemEstimateDto(5, "5", "Story Points")),
                "Expected the item of the Team that inherits its estimation field to show the connection's field and unit, but it showed another estimate. Someone reading the child items must see the estimate the Team's metrics show: take the Team's estimate from the Team and the connection whose id it stores.");
        }

        [Test]
        public async Task ShowTheTeamsOwnEstimateOnAnItemOfATeamWithItsOwnField()
        {
            GivenThreeTeamsOnOneConnectionEachWithAnItemUnderTheFeature();

            var items = await WhenTheChildItemsOfTheFeatureAreOpened(FeatureReference);

            Assert.That(
                items[OwnFieldTeamsItem].Estimate,
                Is.EqualTo(new WorkItemEstimateDto(8, "8", "Hours")),
                "Expected the item of the Team with its own estimation field to show that field and unit, never the connection's default, but it showed another estimate. The Team's own choice wins over what the connection offers.");
        }

        [Test]
        public async Task ShowNoEstimateOnAnItemOfATeamWithNoEstimationField()
        {
            GivenThreeTeamsOnOneConnectionEachWithAnItemUnderTheFeature();

            var items = await WhenTheChildItemsOfTheFeatureAreOpened(FeatureReference);

            Assert.That(
                items[NoFieldTeamsItem].Estimate,
                Is.Null,
                "Expected the item of the Team that chose no estimation field to show no estimate, but it showed one although the item carries values in both fields. A Team that opted out must not be given the connection's default.");
        }

        [Test]
        public async Task ReadTheConnectionOnceForSixItemsOfOneTeamAsForOne()
        {
            GivenOneTeamThatInheritsItsEstimationWithOneItemUnderOneFeatureAndSixUnderAnother();

            var readsForOneItem = await TheConnectionReadsWhileTheChildItemsAreOpened(FeatureReference);
            var readsForSixItems = await TheConnectionReadsWhileTheChildItemsAreOpened(FeatureOfSixItemsReference);

            Assert.That(
                readsForSixItems,
                Is.EqualTo(readsForOneItem).And.GreaterThan(0),
                $"Expected six items of one Team to cost as many reads of the connection as one item, and at least one read, but one item cost {readsForOneItem} and six cost {readsForSixItems}. The Team is read once per Team, not once per row: find each distinct Team before looping over the items.");
        }

        private void GivenThreeTeamsOnOneConnectionEachWithAnItemUnderTheFeature()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = AConnectionOfferingItsEstimationToTeams();

            var inheriting = new Team { Name = "Team Inherit", StoredOn = connection };
            var ownField = new Team { Name = "Team Own", StoredOn = connection }.OwningEstimation(TheTeamsOwnEstimation);
            var noField = new Team { Name = "Team None", StoredOn = connection }.OwningEstimation(EstimationBundle.None);
            context.Teams.AddRange(inheriting, ownField, noField);
            context.SaveChanges();

            context.WorkItems.AddRange(
                AnItemOf(inheriting, InheritingTeamsItem, FeatureReference),
                AnItemOf(ownField, OwnFieldTeamsItem, FeatureReference),
                AnItemOf(noField, NoFieldTeamsItem, FeatureReference));
            context.SaveChanges();

        }

        private void GivenOneTeamThatInheritsItsEstimationWithOneItemUnderOneFeatureAndSixUnderAnother()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var team = new Team { Name = "Team Inherit", StoredOn = AConnectionOfferingItsEstimationToTeams() };
            context.Teams.Add(team);
            context.SaveChanges();

            context.WorkItems.Add(AnItemOf(team, "WI-1", FeatureReference));
            context.WorkItems.AddRange(Enumerable.Range(2, 6).Select(number => AnItemOf(team, $"WI-{number}", FeatureOfSixItemsReference)));
            context.SaveChanges();
        }

        private static WorkTrackingSystemConnection AConnectionOfferingItsEstimationToTeams()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Pinned connection", WorkTrackingSystem = WorkTrackingSystems.Csv };
            connection.EstimationForTeams = ConnectionsEstimation;
            return connection;
        }

        private static WorkItem AnItemOf(Team team, string reference, string featureReference)
        {
            var item = new WorkItem { ReferenceId = reference, Name = $"Item {reference}", ParentReferenceId = featureReference, Order = reference, Team = team };
            item.AdditionalFieldValues[ConnectionsField] = "5";
            item.AdditionalFieldValues[TheTeamsOwnField] = "8";
            return item;
        }

        private async Task<Dictionary<string, WorkItemDto>> WhenTheChildItemsOfTheFeatureAreOpened(string featureReference)
        {
            using var scope = harness.NewScope();
            var response = await ControllerFor(scope, featureReference).GetFeatureWorkItems(1);

            var children = (ItemChildrenDto)((OkObjectResult)response.Result!).Value!;
            return children.Items.ToDictionary(item => item.ReferenceId);
        }

        private async Task<int> TheConnectionReadsWhileTheChildItemsAreOpened(string featureReference)
        {
            connectionReads.StartAfresh();
            await WhenTheChildItemsOfTheFeatureAreOpened(featureReference);
            return connectionReads.Count;
        }

        private static FeaturesController ControllerFor(IServiceScope scope, string featureReference)
        {
            var features = new Mock<IFeatureRepository>();
            features.Setup(repository => repository.GetById(1)).Returns(new Feature { Id = 1, ReferenceId = featureReference, Name = "Checkout revamp" });

            var rbac = new Mock<IRbacAdministrationService>();
            rbac
                .Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().ToArray());

            return new FeaturesController(
                features.Object,
                new WorkItemRepository(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>(), NullLogger<WorkItemRepository>.Instance),
                Mock.Of<IBlackoutPeriodService>(),
                rbac.Object,
                Mock.Of<IBlockedItemService>(),
                Mock.Of<IFeaturePositionMap>(),
                Mock.Of<IFeatureMoveAuthorization>(),
                Mock.Of<IFeatureRankingService>(),
                Mock.Of<IFeatureOrderingPolicyProvider>(),
                new FakeLighthouseClock(TestToday.FrozenNow),
                new DependencyDecision(new DependencyHonourPolicy(), Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures())),
                Mock.Of<IItemForecastReader>(),
                scope.ServiceProvider.GetRequiredService<IUnitReader>(),
                scope.ServiceProvider.GetRequiredService<IConnectionReader>(),
                UpperItemReaders.Of(scope.ServiceProvider),
                scope.ServiceProvider.GetService<IOrganisationStructureQuery>() ?? Mock.Of<IOrganisationStructureQuery>(),
                scope.ServiceProvider.GetRequiredService<Lighthouse.Backend.Modules.WorkItems.Contracts.IFeatureWorkReader>(),
                OpenToTheReader.EveryUnitOf(scope.ServiceProvider));
        }

        /// <summary>Counts each statement a context sends that reads from the connection table, by its name in the database.</summary>
        private sealed class ReadsOfTheConnectionTable : DbCommandInterceptor
        {
            private const string ConnectionTable = "\"WorkTrackingSystemConnections\"";

            private int count;

            public int Count => count;

            public void StartAfresh() => count = 0;

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                NoteItIfItReadsTheTable(command);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                NoteItIfItReadsTheTable(command);
                return ValueTask.FromResult(result);
            }

            private void NoteItIfItReadsTheTable(DbCommand command)
            {
                if (command.CommandText.Contains(ConnectionTable, StringComparison.Ordinal))
                {
                    Interlocked.Increment(ref count);
                }
            }
        }
    }
}
