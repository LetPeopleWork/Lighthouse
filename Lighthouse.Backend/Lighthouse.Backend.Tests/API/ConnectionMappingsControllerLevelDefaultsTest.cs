using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using BackendModels = Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class ConnectionMappingsControllerLevelDefaultsTest
    {
        private const int ConnectionId = 4;

        private Mock<ILevelDefaultsAdministration> levelDefaults = null!;

        [SetUp]
        public void SetUp() => levelDefaults = new Mock<ILevelDefaultsAdministration>();

        [TestCase(true, true)]
        [TestCase(false, false)]
        [TestCase(null, false)]
        public async Task A_save_updates_the_units_now_only_when_asked_to(bool? asked, bool updatesNow)
        {
            levelDefaults.Setup(each => each.Set(ConnectionId, LevelId.Team, It.IsAny<LevelDefaultsEdit>(), null, updatesNow, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LevelDefaultsWriteOutcome.Done([], 0));

            var response = await Subject().SetLevelDefaults(ConnectionId, 1, new LevelDefaultsSaveDto(null, null, null, null, null, null, asked));

            Assert.That(response, Is.TypeOf<NoContentResult>());
        }

        private static IEnumerable<TestCaseData> FirstRefusals()
        {
            yield return new TestCaseData(new LevelDefaultRefusal.NotOfferedOnLevel(SharedSetting.DependencyField, "First."), "level-default-not-offered").SetArgDisplayNames("not offered");
            yield return new TestCaseData(new LevelDefaultRefusal.NotSupportedByTracker(SharedSetting.DependencyField, "First."), "connection-default-not-supported").SetArgDisplayNames("not supported");
            yield return new TestCaseData(new LevelDefaultRefusal.NamesNoFieldOfConnection(SharedSetting.DependencyField, "First."), "connection-default-field-unknown").SetArgDisplayNames("field unknown");
            yield return new TestCaseData(new LevelDefaultRefusal.ParentSourcesCannotBeKept(SharedSetting.ParentSources, "First."), "connection-parent-sources-refused").SetArgDisplayNames("parent sources");
        }

        [TestCaseSource(nameof(FirstRefusals))]
        public async Task A_refused_save_carries_the_first_refusals_code_and_says_every_reason(LevelDefaultRefusal first, string code)
        {
            levelDefaults.Setup(each => each.Set(ConnectionId, LevelId.Team, It.IsAny<LevelDefaultsEdit>(), null, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LevelDefaultsWriteOutcome.Refused([first, new LevelDefaultRefusal.NotOfferedOnLevel(SharedSetting.FeatureOwnerField, "Second.")]));

            var response = await Subject().SetLevelDefaults(ConnectionId, 1, new LevelDefaultsSaveDto(null, null, null, null, null, null, false));

            var problem = response.TheProblem();
            using var _ = Assert.EnterMultipleScope();
            Assert.That(((ObjectResult)response).StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
            Assert.That(problem?.Extensions["code"], Is.EqualTo(code));
            Assert.That(problem?.Title, Is.EqualTo("The level cannot hold these defaults."));
            Assert.That(problem?.Detail, Is.EqualTo("First. Second."));
        }

        [Test]
        public async Task The_mapping_carries_the_defaults_and_version_of_each_level_that_has_them()
        {
            var version = Guid.NewGuid();
            levelDefaults.Setup(each => each.Read(ConnectionId, It.IsAny<CancellationToken>())).ReturnsAsync(new LevelDefaultsRead.Found(ConnectionId, WorkTrackingSystems.Jira,
                [new LevelDefaultsOnLevel(LevelId.Team, LevelPosition.Leaf, new HashSet<SharedSetting>(), BackendModels.LevelDefaults.Empty with { DependencyFieldId = 13 }, version)]));

            var response = await Subject().GetMapping(ConnectionId);

            var levels = ((ConnectionMappingDto)((OkObjectResult)response.Result!).Value!).Levels;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(levels[0].Defaults?.DependencyField, Is.EqualTo(13));
            Assert.That(levels[0].DefaultsVersion, Is.EqualTo(version.ToString()));
            Assert.That(levels[1].Defaults, Is.Null);
        }

        private ConnectionMappingsController Subject()
        {
            var mapping = new Mock<IConnectionMappingAdministration>();
            mapping.Setup(each => each.Read(ConnectionId)).ReturnsAsync(new MappingRead.Found(new ConnectionMappingDetail(ConnectionId, true, "v1", [new MappedLevel(LevelId.Team, 1, []), new MappedLevel(LevelId.Portfolio, 0, [])])));
            return new ConnectionMappingsController(mapping.Object, levelDefaults.Object).AnsweringWithProblemDetails();
        }
    }
}
