using System.Text.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using BackendModels = Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.API.DTO
{
    [TestFixture]
    public class LevelDefaultsDtoTest
    {
        private static readonly JsonSerializerOptions AsTheApi = new(JsonSerializerDefaults.Web);

        private static readonly SharedSetting[] EverySetting = Enum.GetValues<SharedSetting>();

        private static readonly SharedSetting[] ParentSourcesAndEstimation = [SharedSetting.ParentSources, SharedSetting.Estimation];

        [Test]
        public void Every_setting_the_level_holds_is_written_under_its_own_name()
        {
            var values = new BackendModels.LevelDefaults(ParentSources.FromTheLegacyField(11), new EstimationBundle(12, "points", false, []), 13, 14, 15);

            Assert.That(JsonOf(EverySetting, values), Is.EqualTo(
                """{"parentSources":[{"kind":"AdditionalField","additionalFieldDefinitionId":11},{"kind":"TrackerParent"}]"""
                + ""","estimation":{"additionalFieldDefinitionId":12,"unit":"points","useNonNumericEstimation":false,"estimationCategoryValues":[]}"""
                + ""","dependencyField":13,"sizeEstimateField":14,"featureOwnerField":15}"""));
        }

        [Test]
        public void A_setting_the_level_does_not_hold_is_left_out_and_a_held_one_that_is_not_set_is_null()
        {
            Assert.That(JsonOf(ParentSourcesAndEstimation, BackendModels.LevelDefaults.Empty), Is.EqualTo("""{"parentSources":null,"estimation":null}"""));
        }

        [Test]
        public void An_edit_holds_only_the_settings_that_were_sent_each_with_its_value()
        {
            var sent = EditOf("""{"parentSources":[{"kind":"AdditionalField","additionalFieldDefinitionId":11}],"estimation":{"additionalFieldDefinitionId":12,"unit":"points"},"DependencyField":13}""").ToEdit().Sent;

            using var _ = Assert.EnterMultipleScope();
            Assert.That(sent, Has.Count.EqualTo(3));
            Assert.That(((LevelDefaultValue.OfParentSources)sent[SharedSetting.ParentSources]).Entries, Is.EqualTo(new[] { ParentSourceEntry.Field(11) }));
            Assert.That(sent[SharedSetting.Estimation], Is.EqualTo(new LevelDefaultValue.OfEstimation(new EstimationBundle(12, "points", false, []))));
            Assert.That(sent[SharedSetting.DependencyField], Is.EqualTo(new LevelDefaultValue.OfField(13)));
        }

        [Test]
        public void A_setting_sent_as_null_is_cleared_the_parent_sources_to_the_trackers_own_parent()
        {
            var sent = EditOf("""{"parentSources":null,"estimation":null,"sizeEstimateField":null}""").ToEdit().Sent;

            using var _ = Assert.EnterMultipleScope();
            Assert.That(((LevelDefaultValue.OfParentSources)sent[SharedSetting.ParentSources]).Entries, Is.EqualTo(new[] { ParentSourceEntry.TrackerParent }));
            Assert.That(sent[SharedSetting.Estimation], Is.EqualTo(new LevelDefaultValue.OfEstimation(EstimationBundle.None)));
            Assert.That(sent[SharedSetting.SizeEstimateField], Is.EqualTo(new LevelDefaultValue.OfField(null)));
        }

        [Test]
        public void A_null_where_a_parent_source_belongs_is_left_for_the_list_to_refuse()
        {
            var sent = EditOf("""{"parentSources":[null]}""").ToEdit().Sent;

            var outcome = ParentSources.Of(((LevelDefaultValue.OfParentSources)sent[SharedSetting.ParentSources]).Entries);

            Assert.That(outcome.List, Is.Null);
        }

        [Test]
        public void The_version_and_the_choice_to_update_now_are_read_beside_the_settings()
        {
            var version = Guid.NewGuid();

            var edit = EditOf($$"""{"version":"{{version}}","startUpdates":true}""");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(edit.VersionSent(), Is.EqualTo(version));
            Assert.That(edit.StartUpdates, Is.True);
            Assert.That(edit.ToEdit().Sent, Is.Empty);
        }

        [Test]
        public void An_edit_without_a_version_names_none_and_one_with_an_unreadable_version_names_one_no_level_holds()
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(EditOf("{}").VersionSent(), Is.Null);
            Assert.That(EditOf("""{"version":"v1"}""").VersionSent(), Is.Not.Null.And.Not.EqualTo(Guid.Empty));
        }

        [Test]
        public void An_edit_written_out_is_read_back_as_the_same_edit()
        {
            const string anEdit = """{"dependencyField":13,"version":"v1","startUpdates":true}""";

            Assert.That(JsonSerializer.Serialize(EditOf(anEdit), AsTheApi), Is.EqualTo(anEdit));
        }

        [Test]
        public void An_edit_that_does_not_say_whether_to_update_now_is_written_as_one_that_does_not()
        {
            var edit = new LevelDefaultsSaveDto(null, null, null, null, null, null, null);

            Assert.That(JsonSerializer.Serialize(edit, AsTheApi), Is.EqualTo("""{"version":null,"startUpdates":false}"""));
        }

        [Test]
        public void The_defaults_of_a_level_written_out_are_read_back_as_the_same_defaults()
        {
            const string theDefaults = """{"parentSources":null,"dependencyField":13}""";

            Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<LevelDefaultsDto>(theDefaults, AsTheApi), AsTheApi), Is.EqualTo(theDefaults));
        }

        private static string JsonOf(IEnumerable<SharedSetting> held, BackendModels.LevelDefaults values)
            => JsonSerializer.Serialize(LevelDefaultsDto.From(new LevelDefaultsOnLevel(LevelId.Portfolio, LevelPosition.RightAboveTheLeaf, held.ToHashSet(), values, null)), AsTheApi);

        private static LevelDefaultsSaveDto EditOf(string json) => JsonSerializer.Deserialize<LevelDefaultsSaveDto>(json, AsTheApi)!;
    }
}
