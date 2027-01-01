using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application
{
    public class FeatureRankSeederTest
    {
        private static readonly string[] TheTrackersSequence = ["Top of the tracker", "Middle of the tracker", "Bottom of the tracker"];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void CreateTheDatabase() => harness = new ServicePortHarness(services => services.AddWorkItems());

        [TearDown]
        public void DisposeTheDatabase() => harness.Dispose();

        [Test]
        public async Task SeedMissingRanks_WhenThisInstanceAlreadyOwnsTheOrder_StillPlacesInTheOrderTheTrackerGave()
        {
            // The rows go in back to front, so a seed that numbered them in the sequence the store hands
            // them over comes out exactly reversed rather than accidentally right.
            await GivenFeaturesAddedBackToFront();

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var subject = CreateSubjectWhereThisInstanceOwnsTheOrder(scope.ServiceProvider.GetRequiredService<IManualFeatureOrder>());

            await subject.SeedMissingRanks();

            var placed = await context.Features
                .AsNoTracking()
                .OrderBy(feature => feature.ManualRank)
                .Select(feature => feature.Name)
                .ToListAsync();

            Assert.That(placed, Is.EqualTo(TheTrackersSequence).AsCollection);
        }

        [Test]
        public async Task SeedMissingRanks_KeepsAPlaceAlreadyChosen()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Features.Add(new Feature { ReferenceId = "F0", Name = "Moved to the top by hand", Order = "99", ManualRank = 1 });
            await context.SaveChangesAsync();
            var subject = CreateSubjectWhereThisInstanceOwnsTheOrder(scope.ServiceProvider.GetRequiredService<IManualFeatureOrder>());

            await subject.SeedMissingRanks();

            var kept = await context.Features.AsNoTracking().SingleAsync(feature => feature.ReferenceId == "F0");
            Assert.That(kept.ManualRank, Is.EqualTo(1));
        }

        private async Task GivenFeaturesAddedBackToFront()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            context.Features.AddRange(
                new Feature { ReferenceId = "F3", Name = "Bottom of the tracker", Order = "30" },
                new Feature { ReferenceId = "F2", Name = "Middle of the tracker", Order = "20" },
                new Feature { ReferenceId = "F1", Name = "Top of the tracker", Order = "10" });

            await context.SaveChangesAsync();
        }

        private static FeatureRankSeeder CreateSubjectWhereThisInstanceOwnsTheOrder(IManualFeatureOrder manualFeatureOrder)
        {
            var policyProvider = new Mock<IFeatureOrderingPolicyProvider>();
            policyProvider.Setup(provider => provider.GetPolicy()).Returns(FeatureOrderingPolicy.ManualOrder);

            return new FeatureRankSeeder(manualFeatureOrder, new FeatureOrdering(policyProvider.Object));
        }
    }
}
