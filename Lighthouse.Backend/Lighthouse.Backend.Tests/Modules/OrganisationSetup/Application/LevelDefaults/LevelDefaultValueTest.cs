using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using BackendModels = Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.LevelDefaults
{
    [TestFixture]
    public class LevelDefaultValueTest
    {
        private const int EpicLink = 101;

        private const int UnknownField = 987654;

        [Test]
        public void Stored_parent_sources_are_read_in_their_order()
        {
            ParentSourceEntry[] stored = [ParentSourceEntry.Field(EpicLink), ParentSourceEntry.TrackerParent];
            var defaults = BackendModels.LevelDefaults.Empty with { ParentSources = ParentSources.Of(stored).List };

            Assert.That(ParentSourcesStoredIn(defaults), Is.EqualTo(stored));
        }

        [Test]
        public void A_level_without_stored_parent_sources_reads_as_an_empty_list()
        {
            Assert.That(ParentSourcesStoredIn(BackendModels.LevelDefaults.Empty), Is.Empty);
        }

        [Test]
        public void A_list_of_the_trackers_own_parent_alone_names_no_field_and_is_accepted()
        {
            Assert.That(RefusalOf([ParentSourceEntry.TrackerParent]), Is.Null);
        }

        [Test]
        public void A_list_with_one_unknown_field_is_refused_though_its_other_field_is_known()
        {
            var refusal = RefusalOf([ParentSourceEntry.Field(EpicLink), ParentSourceEntry.Field(UnknownField)]);

            Assert.That(refusal, Is.EqualTo(new LevelDefaultRefusal.NamesNoFieldOfConnection(
                SharedSetting.ParentSources,
                "The Value Streams level's Parent sources default names a field this connection does not have. Pick one of its Additional Fields. Nothing was saved.")));
        }

        [Test]
        public void A_list_that_repeats_an_unknown_field_is_refused_for_its_shape_first()
        {
            var refusal = RefusalOf([ParentSourceEntry.Field(UnknownField), ParentSourceEntry.Field(UnknownField)]);

            Assert.That(refusal, Is.EqualTo(new LevelDefaultRefusal.ParentSourcesCannotBeKept(
                SharedSetting.ParentSources,
                "The Value Streams level's Parent sources default cannot be kept: A source is listed twice. Nothing was saved.")));
        }

        private static IEnumerable<TestCaseData> ValuesOfAnotherShape()
        {
            yield return new TestCaseData(SharedSetting.Estimation, new LevelDefaultValue.OfParentSources([ParentSourceEntry.TrackerParent])).SetArgDisplayNames("parent sources for the estimation");
            yield return new TestCaseData(SharedSetting.ParentSources, new LevelDefaultValue.OfEstimation(EstimationBundle.None)).SetArgDisplayNames("an estimation for the parent sources");
        }

        [TestCaseSource(nameof(ValuesOfAnotherShape))]
        public void A_value_of_another_settings_shape_is_never_applied(SharedSetting setting, LevelDefaultValue value)
        {
            Assert.That(
                () => value.AppliedTo(setting, BackendModels.LevelDefaults.Empty),
                Throws.InvalidOperationException.With.Message.StartsWith($"The {setting} setting cannot hold "));
        }

        private static IReadOnlyList<ParentSourceEntry> ParentSourcesStoredIn(BackendModels.LevelDefaults defaults)
            => ((LevelDefaultValue.OfParentSources)LevelDefaultValue.StoredIn(SharedSetting.ParentSources, defaults)).Entries;

        private static LevelDefaultRefusal? RefusalOf(IReadOnlyList<ParentSourceEntry> entries)
        {
            var connection = new WorkTrackingSystemConnection { Name = "Jira", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = EpicLink, DisplayName = "Epic Link", Reference = "customfield_1" });
            var level = new LevelInEdit(connection, new LevelView(LevelId.FromNumber(3), 3, "Value Stream", "Value Streams", "Initiative", "Initiatives"), OwnerTerms.Seeded);
            return new LevelDefaultValue.OfParentSources(entries).RefusalOn(level, SharedSetting.ParentSources);
        }
    }
}
