using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// The words of the refusals a System Admin reads when removing or adding back the level above the Teams, and that
    /// a level the instance does not hold is refused before anything is changed. The wire contract and the port
    /// scenarios pin their status and code; this pins their text.
    /// </summary>
    [TestFixture]
    public class LevelsControllerLevelAboveTest
    {
        private static readonly LevelView Squads = new(LevelId.Team, 1, "Squad", "Squads", "Task", "Tasks");

        private static readonly LevelView Initiatives = new(LevelId.Portfolio, 2, "Initiative", "Initiatives", "Feature", "Features");

        private Mock<ILevelAdministration> levelAdministration = null!;

        [SetUp]
        public void SetUp() => levelAdministration = new Mock<ILevelAdministration>();

        [Test]
        public async Task The_level_where_the_work_is_done_cannot_be_removed_and_nothing_is_tried()
        {
            var response = await Holding(Squads, Initiatives).RemoveLevel(1, CancellationToken.None);

            using var _ = Assert.EnterMultipleScope();
            ThenTheProblemIs(response.TheProblem(), "Level 1 cannot be removed.", "The level where the work is done cannot be removed.");
            levelAdministration.Verify(administration => administration.RemoveLevelAbove(), Times.Never);
        }

        [Test]
        public async Task A_level_the_instance_does_not_hold_is_not_removed_and_nothing_is_tried()
        {
            var response = await Holding(Squads, Initiatives).RemoveLevel(99, CancellationToken.None);

            using var _ = Assert.EnterMultipleScope();
            ThenTheProblemIs(response.TheProblem(), "The level was not removed.", "There is no level above Squads to remove.");
            levelAdministration.Verify(administration => administration.RemoveLevelAbove(), Times.Never);
        }

        [Test]
        public async Task Removing_a_level_before_the_levels_are_built_says_they_are_not_built_yet()
        {
            var response = await NotBuiltYet().RemoveLevel(2, CancellationToken.None);

            ThenTheProblemIs(response.TheProblem(), "The levels are not built yet.",
                "The levels are built by a start-up step that has not run yet. Restart Lighthouse and let it start up completely; the levels are there once it has.");
        }

        [Test]
        public async Task A_level_that_still_holds_units_says_how_many_to_delete_first_in_the_organisations_word()
        {
            levelAdministration.Setup(administration => administration.RemoveLevelAbove()).ReturnsAsync(new LevelWriteOutcome.StillHoldsUnits(2, "Initiatives"));

            var response = await Holding(Squads, Initiatives).RemoveLevel(2, CancellationToken.None);

            ThenTheProblemIs(response.TheProblem(), "Level 2 still holds units.", "Delete the 2 Initiatives first to remove this level.");
        }

        [Test]
        public async Task A_removal_lost_to_another_change_says_to_load_the_levels_again()
        {
            levelAdministration.Setup(administration => administration.RemoveLevelAbove()).ReturnsAsync(new LevelWriteOutcome.ChangedMeanwhile());

            var response = await Holding(Squads, Initiatives).RemoveLevel(2, CancellationToken.None);

            ThenTheProblemIs(response.TheProblem(), "The levels were not changed.", "Someone changed the levels meanwhile. Load them again and retry.");
        }

        [Test]
        public async Task A_level_somebody_else_removed_first_is_answered_as_not_there_and_not_as_an_error()
        {
            levelAdministration.Setup(administration => administration.RemoveLevelAbove()).ReturnsAsync(new LevelWriteOutcome.NotFound());

            var response = await Holding(Squads, Initiatives).RemoveLevel(2, CancellationToken.None);

            ThenTheProblemIs(response.TheProblem(), "The level was not removed.", "There is no level above Squads to remove.");
        }

        [Test]
        public async Task Adding_a_level_before_the_levels_are_built_says_they_are_not_built_yet_and_nothing_is_tried()
        {
            var response = await NotBuiltYet().AddLevel(request: null, CancellationToken.None);

            using var _ = Assert.EnterMultipleScope();
            ThenTheProblemIs(response.Result.TheProblem(), "The levels are not built yet.",
                "The levels are built by a start-up step that has not run yet. Restart Lighthouse and let it start up completely; the levels are there once it has.");
            levelAdministration.Verify(administration => administration.AddLevelAbove(), Times.Never);
        }

        [Test]
        public async Task Adding_a_level_the_structure_cannot_find_says_where_to_read_the_levels()
        {
            levelAdministration.Setup(administration => administration.AddLevelAbove()).ReturnsAsync(new LevelWriteOutcome.NotFound());

            var response = await Holding(Squads).AddLevel(request: null, CancellationToken.None);

            ThenTheProblemIs(response.Result.TheProblem(), "There is no level Squads to add a level above.",
                "Read the levels with GET api/latest/levels; a level is added above the level where the work is done.");
        }

        [Test]
        public async Task Adding_a_level_that_is_there_already_says_so_in_the_organisations_word()
        {
            levelAdministration.Setup(administration => administration.AddLevelAbove()).ReturnsAsync(new LevelWriteOutcome.AlreadyThere());

            var response = await Holding(Squads, Initiatives).AddLevel(request: null, CancellationToken.None);

            ThenTheProblemIs(response.Result.TheProblem(), "The level was not added.", "The level above Squads exists already.");
        }

        private LevelsController Holding(params LevelView[] levels)
        {
            var structureQuery = new Mock<IOrganisationStructureQuery>();
            structureQuery.Setup(query => query.Structure(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StructureRead.Migrated(new OrganisationStructureView(levels)));
            return new LevelsController(structureQuery.Object, levelAdministration.Object, Mock.Of<IUpgradeNoteDismissal>(), Mock.Of<IUnitSettings>()).AnsweringWithProblemDetails();
        }

        private LevelsController NotBuiltYet()
        {
            var structureQuery = new Mock<IOrganisationStructureQuery>();
            structureQuery.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.NotMigrated());
            return new LevelsController(structureQuery.Object, levelAdministration.Object, Mock.Of<IUpgradeNoteDismissal>(), Mock.Of<IUnitSettings>()).AnsweringWithProblemDetails();
        }

        private static void ThenTheProblemIs(Microsoft.AspNetCore.Mvc.ProblemDetails? problem, string title, string detail)
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(problem?.Title, Is.EqualTo(title));
            Assert.That(problem?.Detail, Is.EqualTo(detail));
        }
    }
}
