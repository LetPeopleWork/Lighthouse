using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.GraphQl
{
    [TestFixture]
    public class ConnectionMappingFieldsTest
    {
        [Test]
        public async Task A_connection_deleted_while_it_is_read_still_answers_its_levels_without_defaults()
        {
            var mapping = new ConnectionMappingDetail(4, true, "v1", [new MappedLevel(LevelId.Team, 2, [])]);
            var mappings = Mock.Of<IConnectionMappingAdministration>(port => port.Read(4) == Task.FromResult<MappingRead>(new MappingRead.Found(mapping)));
            var defaults = Mock.Of<ILevelDefaultsAdministration>(port => port.Read(4, CancellationToken.None) == Task.FromResult<LevelDefaultsRead>(new LevelDefaultsRead.ConnectionNotFound(4)));

            var answer = await new ConnectionMappingFields().GetConnectionMapping(4, mappings, defaults, CancellationToken.None);

            var level = answer.Levels.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(level.UnitCount, Is.EqualTo(2));
                Assert.That(level.OfferedDefaults, Is.Empty);
                Assert.That(level.Defaults, Is.Null);
            }
        }
    }
}
