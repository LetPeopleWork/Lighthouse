using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// The words of the not-built refusal: what a caller reads when the levels are asked for before the start-up step
    /// has built them, and what to do about it. The wire contract pins its status and code; this pins its text.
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
    }
}
