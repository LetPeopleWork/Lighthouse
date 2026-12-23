using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// What the levels controller answers once a structure can hold more than two levels: a named add reaches the
    /// service with its names, goes on top whatever level a client names, and answers the level that was added, each
    /// refusal says what to do, and only the top level can be removed by its id.
    /// </summary>
    [TestFixture]
    public class LevelsControllerAddAnywhereTest
    {
        private static readonly LevelView Squads = new(LevelId.Team, 1, "Squad", "Squads", "Task", "Tasks");

        private static readonly LevelView Programs = new(LevelId.FromNumber(3), 2, "Program", "Programs", "Change", "Changes");

        private static readonly LevelView Initiatives = new(LevelId.Portfolio, 3, "Initiative", "Initiatives", "Feature", "Features");

        private static readonly LevelView OnTop = new(LevelId.FromNumber(3), 3, "Program", "Programs", "Change", "Changes");

        private static readonly LevelAddRequest AProgramAboveTheSquads = new(1, "Program", "Programs", "Change", "Changes");

        private static readonly int[] InTheOrderTheySit = [1, 3, 2];

        private Mock<ILevelAdministration> levelAdministration = null!;

        private Mock<IOrganisationStructureQuery> structureQuery = null!;

        [SetUp]
        public void SetUp()
        {
            levelAdministration = new Mock<ILevelAdministration>();
            structureQuery = new Mock<IOrganisationStructureQuery>();
        }

        private static StructureRead.Migrated Holding(params LevelView[] levels) => new StructureRead.Migrated(new OrganisationStructureView(levels));

        private LevelsController Subject(params LevelView[] levels)
        {
            structureQuery.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(Holding(levels));
            return new LevelsController(structureQuery.Object, levelAdministration.Object, Mock.Of<IUpgradeNoteDismissal>(), Mock.Of<IUnitSettings>()).AnsweringWithProblemDetails();
        }

        private void AddingAProgramAnswers(LevelWriteOutcome outcome)
            => levelAdministration.Setup(administration => administration.AddLevelOnTop(new LevelNames("Program", "Programs", "Change", "Changes"))).ReturnsAsync(outcome);

        private static void ThenTheProblemIs(ProblemDetails? problem, string title, string detail)
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(problem?.Title, Is.EqualTo(title));
            Assert.That(problem?.Detail, Is.EqualTo(detail));
        }

        [Test]
        public async Task A_level_with_a_level_above_it_is_not_removed_by_its_id_and_nothing_is_tried()
        {
            var response = await Subject(Squads, Programs, Initiatives).RemoveLevel(3, CancellationToken.None);

            using var _ = Assert.EnterMultipleScope();
            Assert.That((response as ObjectResult)?.StatusCode, Is.EqualTo(404));
            Assert.That(response.TheProblem()?.Extensions["code"]?.ToString(), Is.EqualTo("level-not-found"));
            ThenTheProblemIs(response.TheProblem(), "The level was not removed.", "Level 3 has a level above it. Only the top level can be removed, once it holds no unit.");
            levelAdministration.Verify(administration => administration.RemoveLevelAbove(), Times.Never);
        }

        [Test]
        public async Task The_levels_read_are_answered_in_the_order_they_sit()
        {
            var response = await Subject(Squads, Programs, Initiatives).GetLevels(CancellationToken.None);

            Assert.That(((response.Result as OkObjectResult)?.Value as IEnumerable<LevelDto>)?.Select(level => level.Level), Is.EqualTo(InTheOrderTheySit));
        }

        [Test]
        public async Task A_named_add_answers_the_level_that_was_added()
        {
            structureQuery.SetupSequence(query => query.Structure(It.IsAny<CancellationToken>()))
                .ReturnsAsync(Holding(Squads, Initiatives))
                .ReturnsAsync(Holding(Squads, Initiatives, OnTop));
            AddingAProgramAnswers(new LevelWriteOutcome.Done());

            var response = await new LevelsController(structureQuery.Object, levelAdministration.Object, Mock.Of<IUpgradeNoteDismissal>(), Mock.Of<IUnitSettings>()).AddLevel(AProgramAboveTheSquads, CancellationToken.None);

            using var _ = Assert.EnterMultipleScope();
            Assert.That((response.Result as CreatedAtActionResult)?.Value, Is.EqualTo(new LevelDto(3, 3, "Program", "Programs", "Change", "Changes", 0)));
            levelAdministration.Verify(administration => administration.AddLevelAbove(), Times.Never);
        }

        [TestCase(1)]
        [TestCase(9)]
        public async Task A_client_that_still_names_a_level_to_add_above_adds_on_top_and_is_not_refused(int below)
        {
            AddingAProgramAnswers(new LevelWriteOutcome.NeedsPremium());

            await Subject(Squads, Initiatives).AddLevel(AProgramAboveTheSquads with { Below = below }, CancellationToken.None);

            levelAdministration.Verify(administration => administration.AddLevelOnTop(new LevelNames("Program", "Programs", "Change", "Changes")), Times.Once);
        }

        [Test]
        public async Task A_named_add_that_answers_done_without_a_new_level_is_a_programming_error()
        {
            AddingAProgramAnswers(new LevelWriteOutcome.Done());

            var refusal = await Assert.ThrowsAsync<InvalidOperationException>(() => Subject(Squads, Initiatives).AddLevel(AProgramAboveTheSquads, CancellationToken.None));

            Assert.That(refusal!.Message, Does.Contain("holds no level that was not there before"));
        }

        [TestCase(null, "Programs", null, "Changes", "", "Programs", "", "Changes")]
        [TestCase("Program", null, "Change", null, "Program", "", "Change", "")]
        public async Task A_name_left_out_of_the_body_reaches_the_add_as_an_empty_name(
            string? unitSingular, string? unitPlural, string? itemSingular, string? itemPlural,
            string expectedUnitSingular, string expectedUnitPlural, string expectedItemSingular, string expectedItemPlural)
        {
            levelAdministration.Setup(administration => administration.AddLevelOnTop(It.IsAny<LevelNames>())).ReturnsAsync(new LevelWriteOutcome.NeedsPremium());

            await Subject(Squads, Initiatives).AddLevel(new LevelAddRequest(1, unitSingular, unitPlural, itemSingular, itemPlural), CancellationToken.None);

            levelAdministration.Verify(administration => administration.AddLevelOnTop(
                new LevelNames(expectedUnitSingular, expectedUnitPlural, expectedItemSingular, expectedItemPlural)), Times.Once);
        }

        [Test]
        public async Task A_named_add_with_a_blank_name_names_it()
        {
            AddingAProgramAnswers(new LevelWriteOutcome.NameMissing(["ItemPlural"]));

            var response = await Subject(Squads, Initiatives).AddLevel(AProgramAboveTheSquads, CancellationToken.None);

            ThenTheProblemIs(response.Result.TheProblem(), "The new level needs all four names; ItemPlural is empty.", "Give ItemPlural a name that is not blank and add the level again.");
        }

        [Test]
        public async Task A_third_level_without_Premium_says_how_to_get_it()
        {
            AddingAProgramAnswers(new LevelWriteOutcome.NeedsPremium());

            var response = await Subject(Squads, Initiatives).AddLevel(AProgramAboveTheSquads, CancellationToken.None);

            using var _ = Assert.EnterMultipleScope();
            Assert.That((response.Result as ObjectResult)?.StatusCode, Is.EqualTo(403));
            Assert.That(response.Result.TheProblem()?.Extensions["code"]?.ToString(), Is.EqualTo("level-needs-premium"));
            ThenTheProblemIs(response.Result.TheProblem(), "The level was not added.",
                "More than two levels need a Premium license. Add a Premium license under Settings, then add the level again.");
        }

        [Test]
        public async Task An_add_overtaken_by_another_admin_answers_that_the_levels_changed_meanwhile()
        {
            AddingAProgramAnswers(new LevelWriteOutcome.ChangedMeanwhile());

            var response = await Subject(Squads, Initiatives).AddLevel(AProgramAboveTheSquads, CancellationToken.None);

            using var _ = Assert.EnterMultipleScope();
            Assert.That((response.Result as ObjectResult)?.StatusCode, Is.EqualTo(409));
            Assert.That(response.Result.TheProblem()?.Extensions["code"]?.ToString(), Is.EqualTo("level-changed-meanwhile"));
        }

        [Test]
        public async Task An_add_answered_with_an_outcome_an_add_never_has_is_a_programming_error()
        {
            AddingAProgramAnswers(new LevelWriteOutcome.StillHoldsUnits(1, "Programs"));

            var refusal = await Assert.ThrowsAsync<InvalidOperationException>(() => Subject(Squads, Initiatives).AddLevel(AProgramAboveTheSquads, CancellationToken.None));

            Assert.That(refusal!.Message, Does.Contain("which an add never answers"));
        }

        [Test]
        public async Task A_removal_answered_with_an_outcome_a_removal_never_has_is_a_programming_error()
        {
            levelAdministration.Setup(administration => administration.RemoveLevelAbove()).ReturnsAsync(new LevelWriteOutcome.NeedsPremium());

            var refusal = await Assert.ThrowsAsync<InvalidOperationException>(() => Subject(Squads, Initiatives).RemoveLevel(2, CancellationToken.None));

            Assert.That(refusal!.Message, Does.Contain("Removing level 2 answered").And.Contain("which a removal never answers"));
        }

        [Test]
        public async Task A_rename_answered_with_an_outcome_a_rename_never_has_is_a_programming_error()
        {
            levelAdministration.Setup(administration => administration.Rename(LevelId.Team, It.IsAny<LevelNames>())).ReturnsAsync(new LevelWriteOutcome.NeedsPremium());

            var refusal = await Assert.ThrowsAsync<InvalidOperationException>(() => Subject(Squads, Initiatives).RenameLevel(1, new LevelRenameRequest("Squad", "Squads", "Task", "Tasks")));

            Assert.That(refusal!.Message, Does.Contain("Renaming level 1 answered").And.Contain("which a rename never answers"));
        }
    }
}
