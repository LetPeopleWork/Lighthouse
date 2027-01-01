using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.GraphQl
{
    [TestFixture]
    public class DataFreshnessFieldsTest
    {
        private static readonly int[] LowestLevelFirst = [240, 600, 900];

        [Test]
        public async Task The_levels_are_listed_from_the_lowest_up_however_they_are_held()
        {
            var held = new Dictionary<LevelId, int> { [new LevelId(3)] = 900, [new LevelId(1)] = 240, [new LevelId(2)] = 600 };
            var freshness = Mock.Of<ILevelFreshnessSettings>(settings => settings.All(It.IsAny<CancellationToken>()) == Task.FromResult<IReadOnlyDictionary<LevelId, int>>(held));

            var answer = await new DataFreshnessFields().GetDataFreshness(freshness, CancellationToken.None);

            Assert.That(answer.Select(value => value.MaxAgeMinutes), Is.EqualTo(LowestLevelFirst));
        }
    }
}
