using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// The words of the controller's refusals: what a caller reads when the levels are asked for before the start-up
    /// step has built them, or when a type line that is not shown is dismissed, and what to do about it. The wire
    /// contracts pin their status and code; this pins their text.
    /// </summary>
    [TestFixture]
    public class LevelsControllerTest
    {
        [Test]
        public async Task Before_the_levels_are_built_the_refusal_says_so_and_how_to_get_them_built()
        {
            var structureQuery = new Mock<IOrganisationStructureQuery>();
            structureQuery.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.NotMigrated());
            var subject = new LevelsController(structureQuery.Object, Mock.Of<ILevelAdministration>()).AnsweringWithProblemDetails();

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
            var levelAdministration = new Mock<ILevelAdministration>();
            levelAdministration.Setup(administration => administration.DismissTypeOnBothLevels(4, "Bug")).ReturnsAsync(new LevelWriteOutcome.NotFound());
            var subject = new LevelsController(Mock.Of<IOrganisationStructureQuery>(), levelAdministration.Object).AnsweringWithProblemDetails();

            var response = await subject.DismissTypeOnBothLevels(new UpgradeNoteDismissalRequest(4, "Bug"));

            var problem = response.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Title, Is.EqualTo("Type Bug is not on both levels of connection 4, so there is no such upgrade note to dismiss."));
                Assert.That(problem?.Detail, Is.EqualTo("Read the upgrade notes again under Organization, Structure & terms, and dismiss a type line that is shown there."));
            }
        }
    }
}
