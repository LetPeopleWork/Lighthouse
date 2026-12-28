using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.DemoData;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DemoData;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;

namespace Lighthouse.Backend.Tests.Platform.DemoData
{
    public class DemoUnitsTest
    {
        private static readonly WorkTrackingSystemConnection Connection = new() { Id = 18 };

        private Mock<IUnitStore> unitStore;
        private Mock<IDemoDataFactory> factory;
        private Mock<ILeafCapacityStore> leafCapacities;
        private Mock<IDefaultSizeGuessStore> sizeGuesses;
        private RefinementSettingsHeldInMemory refinementSettings;
        private Mock<IDemoLevels> levels;
        private DemoUnits subject;

        [SetUp]
        public void SetUp()
        {
            unitStore = new Mock<IUnitStore>();
            factory = new Mock<IDemoDataFactory>();
            leafCapacities = new Mock<ILeafCapacityStore>();
            sizeGuesses = new Mock<IDefaultSizeGuessStore>();
            refinementSettings = new RefinementSettingsHeldInMemory();
            levels = new Mock<IDemoLevels>();
            subject = new DemoUnits(unitStore.Object, factory.Object, leafCapacities.Object, sizeGuesses.Object, refinementSettings, levels.Object);
        }

        [Test]
        public async Task A_loaded_leaf_unit_is_saved_with_its_capacity_and_its_refinement_settings()
        {
            var leafUnit = new Team { Id = 86 };
            var settings = new RefinementSettings();
            factory.Setup(x => x.CreateDemoTeam("a leaf unit")).Returns(leafUnit);
            factory.Setup(x => x.CreateDemoRefinementSettings("a leaf unit")).Returns(settings);
            var capacityStaged = false;
            leafCapacities.Setup(x => x.StageForNewTeamFromItsColumns(leafUnit, It.IsAny<CancellationToken>())).Callback(() => capacityStaged = true);
            var capacityStagedWhenSaved = false;
            RefinementSettings? settingsWhenSaved = null;
            unitStore.Setup(x => x.SaveChanges()).Callback(() =>
            {
                capacityStagedWhenSaved = capacityStaged;
                settingsWhenSaved = refinementSettings.Of(leafUnit.Id);
            });
            var scenario = new DemoDataScenario();
            scenario.Teams.Add("a leaf unit");

            await subject.AddTeamsForScenarios([scenario], Connection);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(capacityStagedWhenSaved, Is.True, "The capacity was not staged when the unit was saved.");
                Assert.That(settingsWhenSaved, Is.SameAs(settings));
            }
        }

        [Test]
        public async Task A_loaded_upper_unit_is_saved_with_its_default_size_guess()
        {
            var upperUnit = new Portfolio { Id = 42, Name = "an upper unit" };
            factory.Setup(x => x.CreateDemoProject("an upper unit")).Returns(upperUnit);
            var staged = new List<Portfolio>();
            sizeGuesses.Setup(x => x.StageForNewPortfolioFromItsColumns(It.IsAny<Portfolio>(), It.IsAny<CancellationToken>()))
                .Callback((Portfolio unit, CancellationToken _) => staged.Add(unit));
            var savedWith = new List<Portfolio>();
            unitStore.Setup(x => x.SaveChanges()).Callback(() => savedWith.AddRange(staged));
            var scenario = new DemoDataScenario();
            scenario.Projects.Add("an upper unit");

            await subject.AddProjectsForSceanrios([scenario], Connection);

            Assert.That(savedWith, Is.EqualTo(new[] { upperUnit }));
        }

        [Test]
        public async Task A_load_without_a_top_level_unit_asks_for_no_level_and_adds_no_unit()
        {
            await subject.AddTopLevelUnitsForScenarios([new DemoDataScenario()], Connection);

            using (Assert.EnterMultipleScope())
            {
                levels.Verify(x => x.ALevelAboveTheOneRightAboveTheTeams(It.IsAny<NewLevelWords>()), Times.Never);
                unitStore.Verify(x => x.Add(It.IsAny<Portfolio>()), Times.Never);
            }
        }
    }
}
