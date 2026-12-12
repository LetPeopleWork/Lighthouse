using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>A mapping with no level row still reads as a version, and text no read answered is not one.</summary>
    [TestFixture]
    public class MappingVersionTest
    {
        [Test]
        public void A_mapping_without_level_rows_reads_as_the_version_of_nothing_stored()
        {
            Assert.That(MappingVersion.Of([]), Is.EqualTo("none"),
                "WHAT: no level rows read as an empty version. WHY: an empty version is refused by every write, so the admin could never edit the mapping. HOW: answer the version of nothing stored.");
        }

        [Test]
        public void The_version_of_nothing_stored_reads_back_as_no_tokens()
        {
            Assert.That(MappingVersion.Parse("none"), Is.Empty);
        }

        [Test]
        public void A_version_names_each_level_by_its_number_in_level_order_whatever_order_the_rows_come_in()
        {
            var levelAbove = new ConnectionLevelMappingRecord { LevelKey = 2, ConcurrencyToken = Guid.Parse("22222222-2222-2222-2222-222222222222") };
            var teamLevel = new ConnectionLevelMappingRecord { LevelKey = 1, ConcurrencyToken = Guid.Parse("11111111-1111-1111-1111-111111111111") };

            Assert.That(MappingVersion.Of([levelAbove, teamLevel]),
                Is.EqualTo("1=11111111111111111111111111111111;2=22222222222222222222222222222222"));
        }

        [Test]
        public void A_version_a_read_answered_reads_back_as_the_token_of_each_level()
        {
            var teamToken = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var levelAboveToken = Guid.Parse("22222222-2222-2222-2222-222222222222");
            var version = MappingVersion.Of([
                new ConnectionLevelMappingRecord { LevelKey = 1, ConcurrencyToken = teamToken },
                new ConnectionLevelMappingRecord { LevelKey = 2, ConcurrencyToken = levelAboveToken },
            ]);

            Assert.That(MappingVersion.Parse(version), Is.EquivalentTo(new Dictionary<string, Guid?> { ["1"] = teamToken, ["2"] = levelAboveToken }));
        }

        [TestCase("")]
        [TestCase(";")]
        [TestCase("Team")]
        [TestCase("Team=not-a-token")]
        public void Text_no_read_answered_is_not_a_version(string version)
        {
            Assert.That(MappingVersion.Parse(version), Is.Null,
                $"WHAT: '{version}' read as a version. WHY: a write sent with it would be taken as if nothing were stored. HOW: answer no version for text a read never answers.");
        }
    }
}
