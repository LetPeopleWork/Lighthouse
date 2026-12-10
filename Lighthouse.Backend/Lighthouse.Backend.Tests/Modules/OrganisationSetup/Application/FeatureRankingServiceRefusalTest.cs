using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application
{
    public class FeatureRankingServiceRefusalTest
    {
        private const int NoSuchFeature = 987654;

        private ServicePortHarness harness = null!;

        private Mock<IDomainEventDispatcher> dispatcher = null!;

        [SetUp]
        public void CreateTheDatabase()
        {
            dispatcher = new Mock<IDomainEventDispatcher>();
            harness = new ServicePortHarness(services =>
            {
                services.AddOrganisationSetup();
                services.AddWorkItems();
                services.AddSingleton(dispatcher.Object);
            });
        }

        [TearDown]
        public void DisposeTheDatabase() => harness.Dispose();

        [Test]
        public async Task PlaceAsync_WhenTheFeatureDoesNotExist_ReportsFeatureNotFoundAndChangesNothing()
        {
            var ids = await GivenTwoPlacedFeatures();

            var placement = await WhenAMoveIsAsked(NoSuchFeature, ids[0]);

            Assert.That(placement, Is.EqualTo(FeatureMovePlacement.FeatureNotFound));
            await ThenNothingChangedAndNothingWasAnnounced();
        }

        [Test]
        public async Task PlaceAsync_WhenTheTargetDoesNotExist_ReportsTargetNotFoundAndChangesNothing()
        {
            var ids = await GivenTwoPlacedFeatures();

            var placement = await WhenAMoveIsAsked(ids[1], NoSuchFeature);

            Assert.That(placement, Is.EqualTo(FeatureMovePlacement.TargetNotFound));
            await ThenNothingChangedAndNothingWasAnnounced();
        }

        private async Task<List<int>> GivenTwoPlacedFeatures()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var rows = new List<Feature>
            {
                new() { ReferenceId = "F1", Name = "First", Order = "10", ManualRank = 1 },
                new() { ReferenceId = "F2", Name = "Second", Order = "20", ManualRank = 2 },
            };
            context.Features.AddRange(rows);
            await context.SaveChangesAsync();

            return [.. rows.Select(row => row.Id)];
        }

        private async Task<FeatureMovePlacement> WhenAMoveIsAsked(int featureId, int targetFeatureId)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IFeatureRankingService>().PlaceAsync(featureId, targetFeatureId, placeBefore: true);
        }

        private async Task ThenNothingChangedAndNothingWasAnnounced()
        {
            using var scope = harness.NewScope();
            var places = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features
                .AsNoTracking()
                .OrderBy(feature => feature.Id)
                .Select(feature => feature.ManualRank)
                .ToListAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(places, Is.EqualTo(new int?[] { 1, 2 }).AsCollection, "WHAT: a refused move changed a place. WHY: a refusal must leave the order as it was. HOW: return an empty sequence from the arrange function.");
                dispatcher.Verify(
                    announcer => announcer.PublishAsync(It.IsAny<FeatureRankChanged>(), It.IsAny<CancellationToken>()),
                    Times.Never,
                    "WHAT: a refused move was announced. WHY: a forecast would run for an order nobody chose. HOW: announce only a Placed move.");
            }
        }
    }
}
