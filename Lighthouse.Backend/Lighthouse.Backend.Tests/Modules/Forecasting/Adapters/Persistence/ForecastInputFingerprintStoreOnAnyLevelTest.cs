using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Adapters.Persistence
{
    /// <summary>
    /// The forecast input fingerprint belongs to the upper units right above the leaf units, whatever level sits on that
    /// place: a unit there records it under its own level, and a unit further up records none.
    /// </summary>
    [TestFixture]
    public class ForecastInputFingerprintStoreOnAnyLevelTest
    {
        private const string Fresh = "fresh";

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        private static StructureRead.Migrated Levels(params (LevelId Level, int Place)[] levels)
            => new(new OrganisationStructureView([.. levels.Select(level => new LevelView(level.Level, level.Place, "Unit", "Units", "Item", "Items"))]));

        private async Task<int> AStoredUpperUnitOn(LevelId level)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();
            var upperUnit = new Portfolio { Name = "Digital", WorkTrackingSystemConnectionId = connection.Id };
            upperUnit.PlaceOnUpperLevel(level);
            context.Portfolios.Add(upperUnit);
            await context.SaveChangesAsync();
            return upperUnit.Id;
        }

        private async Task<bool> FirstRecorded(int unit, StructureRead structure)
        {
            using var scope = harness.NewScope();
            var structureQuery = new Mock<IOrganisationStructureQuery>();
            structureQuery.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(structure);
            var store = new ForecastInputFingerprintStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>(), structureQuery.Object);
            return await store.TrySet(UnitId.ForPortfolio(unit), null, Fresh, CancellationToken.None);
        }

        private async Task<IReadOnlyList<(int Unit, int Level, string? Fingerprint)>> TheFingerprintsHeld()
        {
            using var scope = harness.NewScope();
            return [.. (await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().ForecastFingerprints.AsNoTracking()
                .Select(held => new { held.PortfolioId, Level = EF.Property<int>(held, "PortfolioLevelId"), held.Fingerprint })
                .ToListAsync())
                .Select(held => (held.PortfolioId, held.Level, held.Fingerprint))];
        }

        [Test]
        public async Task A_unit_on_the_place_right_above_the_leaf_units_records_its_fingerprint_under_its_own_level()
        {
            var digital = await AStoredUpperUnitOn(Programs);

            var recorded = await FirstRecorded(digital, Levels((LevelId.Team, 1), (Programs, 2), (LevelId.Portfolio, 3)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recorded, Is.True);
                Assert.That(await TheFingerprintsHeld(), Is.EqualTo(new[] { (digital, Programs.Id, (string?)Fresh) }));
            }
        }

        [Test]
        public async Task A_unit_further_up_records_no_fingerprint()
        {
            var roadmap = await AStoredUpperUnitOn(LevelId.Portfolio);

            var recorded = await FirstRecorded(roadmap, Levels((LevelId.Team, 1), (Programs, 2), (LevelId.Portfolio, 3)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recorded, Is.False);
                Assert.That(await TheFingerprintsHeld(), Is.Empty);
            }
        }
    }
}
