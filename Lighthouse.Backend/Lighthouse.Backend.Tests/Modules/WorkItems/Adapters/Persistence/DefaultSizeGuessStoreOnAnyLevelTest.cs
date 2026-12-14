using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>
    /// Only the upper units right above the leaf units guess the size of their items, whatever level sits on that place:
    /// a unit there keeps its guess under its own level, and a unit further up keeps none and still saves its settings.
    /// </summary>
    [TestFixture]
    public class DefaultSizeGuessStoreOnAnyLevelTest
    {
        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly DefaultSizeGuessValues WhatASaveAsksFor = new(11, false, 30, 95, ["New", "Ready"]);

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        private static StructureRead.Migrated Levels(params (LevelId Level, int Place)[] levels)
            => new(new OrganisationStructureView([.. levels.Select(level => new LevelView(level.Level, level.Place, "Unit", "Units", "Item", "Items"))]));

        private static StructureRead.Migrated ProgramsRightAboveTheLeafUnits() => Levels((LevelId.Team, 1), (Programs, 2), (LevelId.Portfolio, 3));

        private static StructureRead.Migrated ProgramsOnTop() => Levels((LevelId.Team, 1), (LevelId.Portfolio, 2), (Programs, 3));

        private static DefaultSizeGuessStore StoreOver(LighthouseAppContext context, StructureRead structure)
        {
            var structureQuery = new Mock<IOrganisationStructureQuery>();
            structureQuery.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(structure);
            return new DefaultSizeGuessStore(context, structureQuery.Object);
        }

        private static Portfolio AnUpperUnitOn(LevelId level, string name, int connectionId)
        {
            var upperUnit = new Portfolio { Name = name, WorkTrackingSystemConnectionId = connectionId };
            upperUnit.PlaceOnUpperLevel(level);
            return upperUnit;
        }

        private async Task<int> AConnection()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();
            return connection.Id;
        }

        private async Task<int> AStoredUpperUnitOn(LevelId level)
        {
            var connection = await AConnection();
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var upperUnit = AnUpperUnitOn(level, "Digital", connection);
            context.Portfolios.Add(upperUnit);
            await context.SaveChangesAsync();
            return upperUnit.Id;
        }

        private async Task StagedAndSaved(int unit, StructureRead structure)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            await StoreOver(context, structure).Stage(UnitId.ForPortfolio(unit), WhatASaveAsksFor, new GuessedSizeUpdate.Keep(), CancellationToken.None);
            await context.SaveChangesAsync();
        }

        private async Task<IReadOnlyList<(int Unit, int Level)>> TheGuessesHeld()
        {
            using var scope = harness.NewScope();
            return [.. (await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Set<DefaultSizeGuess>().AsNoTracking().ToListAsync())
                .Select(guess => (guess.PortfolioId, guess.PortfolioLevelId))];
        }

        [Test]
        public async Task A_unit_on_the_place_right_above_the_leaf_units_keeps_its_guess_under_its_own_level()
        {
            var digital = await AStoredUpperUnitOn(Programs);

            await StagedAndSaved(digital, ProgramsRightAboveTheLeafUnits());

            Assert.That(await TheGuessesHeld(), Is.EqualTo(new[] { (digital, Programs.Id) }));
        }

        [Test]
        public async Task A_unit_further_up_saves_its_settings_and_keeps_no_guess()
        {
            var digital = await AStoredUpperUnitOn(Programs);

            await StagedAndSaved(digital, ProgramsOnTop());

            Assert.That(await TheGuessesHeld(), Is.Empty);
        }

        [Test]
        public async Task A_new_unit_further_up_is_saved_without_a_guess()
        {
            var connection = await AConnection();
            using (var scope = harness.NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var upperUnit = AnUpperUnitOn(Programs, "Digital", connection);
                await StoreOver(context, ProgramsOnTop()).StageForNewPortfolio(upperUnit, WhatASaveAsksFor, CancellationToken.None);
                context.Portfolios.Add(upperUnit);
                await context.SaveChangesAsync();
            }

            Assert.That(await TheGuessesHeld(), Is.Empty);
        }
    }
}
