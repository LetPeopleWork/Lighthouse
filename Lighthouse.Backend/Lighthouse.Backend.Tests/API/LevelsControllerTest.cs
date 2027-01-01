using System.Reflection;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// The words of the controller's refusals: what a caller reads when the levels are asked for before the start-up
    /// step has built them, when a type line that is not shown is dismissed, or when a rename is refused, and what to
    /// do about it. The wire contracts and the port scenarios pin their status and code; this pins their text, and who
    /// may call each action.
    /// </summary>
    [TestFixture]
    public class LevelsControllerTest
    {
        [Test]
        public async Task Before_the_levels_are_built_the_refusal_says_so_and_how_to_get_them_built()
        {
            var structureQuery = new Mock<IOrganisationStructureQuery>();
            structureQuery.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.NotMigrated());
            var subject = new LevelsController(structureQuery.Object, Mock.Of<ILevelAdministration>(), Mock.Of<IUpgradeNoteDismissal>(), Mock.Of<IUnitSettings>()).AnsweringWithProblemDetails();

            var response = await subject.GetLevels(CancellationToken.None);

            var problem = response.Result.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Title, Is.EqualTo("The levels are not built yet."));
                Assert.That(problem?.Detail, Is.EqualTo(
                    "The levels are built by a start-up step that has not run yet. Restart Lighthouse and let it start up completely; the levels are there once it has."));
            }
        }

        [Test]
        public async Task Dismissing_a_type_line_that_is_not_shown_says_which_one_and_where_to_find_the_lines_to_dismiss()
        {
            var dismissal = new Mock<IUpgradeNoteDismissal>();
            dismissal.Setup(service => service.DismissTypeOnBothLevels(4, "Bug")).ReturnsAsync(new LevelWriteOutcome.NotFound());
            var subject = new LevelsController(Mock.Of<IOrganisationStructureQuery>(), Mock.Of<ILevelAdministration>(), dismissal.Object, Mock.Of<IUnitSettings>()).AnsweringWithProblemDetails();

            var response = await subject.DismissTypeOnBothLevels(new UpgradeNoteDismissalRequest(4, "Bug"));

            var problem = response.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Title, Is.EqualTo("Type Bug is not on both levels of connection 4, so there is no such upgrade note to dismiss."));
                Assert.That(problem?.Detail, Is.EqualTo("Read the upgrade notes again under Organization, Structure & terms, and dismiss a type line that is shown there."));
            }
        }

        [Test]
        public async Task Refreshing_every_level_hands_the_request_to_the_unit_settings()
        {
            var unitSettings = new Mock<IUnitSettings>();
            var subject = new LevelsController(Mock.Of<IOrganisationStructureQuery>(), Mock.Of<ILevelAdministration>(), Mock.Of<IUpgradeNoteDismissal>(), unitSettings.Object);

            var response = await subject.RefreshEveryLevel(CancellationToken.None);

            Assert.That(response, Is.InstanceOf<NoContentResult>());
            unitSettings.Verify(settings => settings.RequestRefreshOfEveryUnit(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void Refreshing_every_level_is_for_a_System_Admin_with_a_Premium_license()
        {
            var action = typeof(LevelsController).GetMethod(nameof(LevelsController.RefreshEveryLevel))!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(action.GetCustomAttribute<RbacGuardAttribute>()?.Requirement, Is.EqualTo(RbacGuardRequirement.SystemAdmin));
                Assert.That(action.GetCustomAttribute<LicenseGuardAttribute>()?.RequirePremium, Is.True);
            }
        }

        [TestCase(nameof(LevelsController.GetLevels), true, null, false)]
        [TestCase(nameof(LevelsController.GetLevelsMappedOn), true, null, false)]
        [TestCase(nameof(LevelsController.GetUpgradeNotes), false, RbacGuardRequirement.SystemAdmin, false)]
        [TestCase(nameof(LevelsController.AddLevel), false, RbacGuardRequirement.SystemAdmin, false)]
        [TestCase(nameof(LevelsController.RenameLevel), false, RbacGuardRequirement.SystemAdmin, true)]
        [TestCase(nameof(LevelsController.RemoveLevel), false, RbacGuardRequirement.SystemAdmin, false)]
        [TestCase(nameof(LevelsController.DismissTypeOnBothLevels), false, RbacGuardRequirement.SystemAdmin, false)]
        public void Each_level_action_is_guarded_as_published(string actionName, bool anyoneSignedIn, RbacGuardRequirement? right, bool premium)
        {
            var action = typeof(LevelsController).GetMethod(actionName)!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(typeof(LevelsController).GetCustomAttribute<AuthorizeAttribute>(), Is.Not.Null);
                Assert.That(action.GetCustomAttribute<SignedInOnlyAttribute>() is not null, Is.EqualTo(anyoneSignedIn));
                Assert.That(action.GetCustomAttribute<RbacGuardAttribute>()?.Requirement, Is.EqualTo(right));
                Assert.That(action.GetCustomAttribute<LicenseGuardAttribute>()?.RequirePremium ?? false, Is.EqualTo(premium));
            }
        }

        private static LevelsController RenamingWith(LevelNames names, LevelWriteOutcome outcome)
        {
            var levelAdministration = new Mock<ILevelAdministration>();
            levelAdministration.Setup(administration => administration.Rename(LevelId.Team, names)).ReturnsAsync(outcome);
            return new LevelsController(Mock.Of<IOrganisationStructureQuery>(), levelAdministration.Object, Mock.Of<IUpgradeNoteDismissal>(), Mock.Of<IUnitSettings>()).AnsweringWithProblemDetails();
        }

        [Test]
        public async Task A_rename_with_every_name_left_out_reaches_the_rename_as_four_empty_names_and_the_refusal_names_all_four()
        {
            var subject = RenamingWith(new LevelNames("", "", "", ""), new LevelWriteOutcome.NameMissing(["UnitSingular", "UnitPlural", "ItemSingular", "ItemPlural"]));

            var response = await subject.RenameLevel(1, new LevelRenameRequest(null, null, null, null));

            var problem = response.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Title, Is.EqualTo("Level 1 needs all four names; UnitSingular, UnitPlural, ItemSingular, ItemPlural are empty."));
                Assert.That(problem?.Detail, Is.EqualTo("Give UnitSingular, UnitPlural, ItemSingular, ItemPlural a name that is not blank and save the rename again."));
            }
        }

        [Test]
        public async Task A_rename_with_one_empty_name_says_that_name_is_empty()
        {
            var subject = RenamingWith(new LevelNames("Squad", "", "Ticket", "Tickets"), new LevelWriteOutcome.NameMissing(["UnitPlural"]));

            var response = await subject.RenameLevel(1, new LevelRenameRequest("Squad", "", "Ticket", "Tickets"));

            Assert.That(response.TheProblem()?.Title, Is.EqualTo("Level 1 needs all four names; UnitPlural is empty."));
        }

        [Test]
        public async Task Renaming_a_level_there_is_not_says_where_to_read_the_levels_that_can_be_renamed()
        {
            var subject = RenamingWith(new LevelNames("Squad", "Squads", "Ticket", "Tickets"), new LevelWriteOutcome.NotFound());

            var response = await subject.RenameLevel(1, new LevelRenameRequest("Squad", "Squads", "Ticket", "Tickets"));

            var problem = response.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Title, Is.EqualTo("There is no level 1 to rename."));
                Assert.That(problem?.Detail, Is.EqualTo("Read the levels with GET api/latest/levels and rename one of the levels it answers, by the number in its level field."));
            }
        }

        [Test]
        public async Task A_rename_lost_to_another_change_says_to_read_the_levels_again()
        {
            var subject = RenamingWith(new LevelNames("Squad", "Squads", "Ticket", "Tickets"), new LevelWriteOutcome.ChangedMeanwhile());

            var response = await subject.RenameLevel(1, new LevelRenameRequest("Squad", "Squads", "Ticket", "Tickets"));

            var problem = response.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Title, Is.EqualTo("Level 1 was not renamed, because the levels changed after they were read."));
                Assert.That(problem?.Detail, Is.EqualTo(
                    "Someone else changed the levels at the same time. Read the levels again under Organization, Structure & terms, and rename the level from what is shown there."));
            }
        }
    }
}
