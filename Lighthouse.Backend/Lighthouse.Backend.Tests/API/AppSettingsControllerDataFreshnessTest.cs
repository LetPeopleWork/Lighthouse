using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>The settings read lists every level's freshness value under the level's number.</summary>
    [TestFixture]
    public class AppSettingsControllerDataFreshnessTest
    {
        [Test]
        public async Task Reading_the_data_freshness_lists_each_level_with_its_value()
        {
            var levelFreshnessSettings = new Mock<ILevelFreshnessSettings>();
            levelFreshnessSettings.Setup(x => x.All(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<LevelId, int> { [LevelId.Team] = 240, [LevelId.Portfolio] = 600 });
            var subject = new AppSettingsController(Mock.Of<IAppSettingService>(), levelFreshnessSettings.Object);

            var response = await subject.GetDataFreshness(CancellationToken.None);

            var values = (IEnumerable<DataFreshnessDto>)((OkObjectResult)response.Result!).Value!;
            Assert.That(values.Select(value => (value.LevelId, value.MaxAgeMinutes)), Is.EquivalentTo(new[] { (1, 240), (2, 600) }));
        }
    }
}
