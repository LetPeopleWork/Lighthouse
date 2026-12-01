using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Domain.Mapping
{
    /// <summary>The item types a connection lists per level, and which share of a level a unit asking for some types reads.</summary>
    [TestFixture]
    public class ConnectionMappingTest
    {
        private static T[] Values<T>(params T[] items) => items;

        private const int ConnectionId = 7;

        private static ConnectionMapping Filled(string[] team, string[] portfolio)
            => ConnectionMapping.From(ConnectionId, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = team, [LevelId.Portfolio] = portfolio });

        [Test]
        public void The_create_defaults_list_what_a_new_Team_and_Portfolio_start_with()
        {
            var mapping = ConnectionMapping.WithCreateDefaults(ConnectionId, true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mapping.ConnectionId, Is.EqualTo(ConnectionId));
                Assert.That(mapping.TypesOn(LevelId.Team), Is.EqualTo(Values("User Story", "Bug")));
                Assert.That(mapping.TypesOn(LevelId.Portfolio), Is.EqualTo(Values("Epic")));
                Assert.That(mapping.OriginOf(LevelId.Team), Is.EqualTo(MappingOrigin.CreateDefaults));
                Assert.That(mapping.OriginOf(LevelId.Portfolio), Is.EqualTo(MappingOrigin.CreateDefaults));
                Assert.That(mapping.MappedLevels, Is.EquivalentTo(new[] { LevelId.Team, LevelId.Portfolio }));
            }
        }

        [Test]
        public void The_create_defaults_of_a_connector_without_item_types_list_nothing()
        {
            var mapping = ConnectionMapping.WithCreateDefaults(new WorkTrackingSystemConnection { Id = ConnectionId, Name = "Linear", WorkTrackingSystem = WorkTrackingSystems.Linear });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mapping.ConnectionId, Is.EqualTo(ConnectionId));
                Assert.That(mapping.TypesOn(LevelId.Team), Is.Empty);
                Assert.That(mapping.TypesOn(LevelId.Portfolio), Is.Empty);
                Assert.That(mapping.OriginOf(LevelId.Team), Is.EqualTo(MappingOrigin.CreateDefaults));
            }
        }

        [Test]
        public void The_create_defaults_of_a_Jira_connection_list_the_default_types()
        {
            var mapping = ConnectionMapping.WithCreateDefaults(new WorkTrackingSystemConnection { Id = ConnectionId, Name = "Jira", WorkTrackingSystem = WorkTrackingSystems.Jira });

            Assert.That(mapping.TypesOn(LevelId.Portfolio), Is.EqualTo(Values("Epic")));
        }

        [Test]
        public void A_mapping_filled_from_units_lists_each_type_once_whatever_the_case_in_its_first_spelling()
        {
            var mapping = Filled(["Bug", "bug", "Story"], ["Epic"]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mapping.TypesOn(LevelId.Team), Is.EqualTo(Values("Bug", "Story")));
                Assert.That(mapping.OriginOf(LevelId.Team), Is.EqualTo(MappingOrigin.FilledFromUnits));
                Assert.That(mapping.OriginOf(LevelId.Portfolio), Is.EqualTo(MappingOrigin.FilledFromUnits));
            }
        }

        [Test]
        public void A_level_without_a_list_lists_nothing_and_counts_as_filled_from_units()
        {
            var mapping = ConnectionMapping.From(
                ConnectionId,
                new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Bug"] },
                new Dictionary<LevelId, MappingOrigin> { [LevelId.Team] = MappingOrigin.WrittenByAdmin });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mapping.MappedLevels, Is.EqualTo(new[] { LevelId.Team }));
                Assert.That(mapping.TypesOn(LevelId.Portfolio), Is.Empty);
                Assert.That(mapping.OriginOf(LevelId.Team), Is.EqualTo(MappingOrigin.WrittenByAdmin));
                Assert.That(mapping.OriginOf(LevelId.Portfolio), Is.EqualTo(MappingOrigin.FilledFromUnits));
            }
        }

        [TestCase(WorkTrackingSystems.Linear, false)]
        [TestCase(WorkTrackingSystems.Jira, true)]
        [TestCase(WorkTrackingSystems.AzureDevOps, true)]
        [TestCase(WorkTrackingSystems.Csv, true)]
        [TestCase(WorkTrackingSystems.ServiceNow, true)]
        public void Only_Linear_has_no_item_types(WorkTrackingSystems tracker, bool usesItemTypes)
        {
            Assert.That(ConnectionMapping.UsesItemTypes(tracker), Is.EqualTo(usesItemTypes));
        }

        [TestCase(WorkTrackingSystems.Jira, true)]
        [TestCase(WorkTrackingSystems.AzureDevOps, true)]
        [TestCase(WorkTrackingSystems.Csv, true)]
        [TestCase(WorkTrackingSystems.ServiceNow, false)]
        [TestCase(WorkTrackingSystems.Linear, false)]
        public void A_unit_with_no_types_needs_some_only_where_its_query_is_narrowed_by_them(WorkTrackingSystems tracker, bool needsItemTypes)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ConnectionMapping.NeedsItemTypes(tracker, []), Is.EqualTo(needsItemTypes));
                Assert.That(ConnectionMapping.NeedsItemTypes(tracker, ["Bug"]), Is.False);
            }
        }

        [Test]
        public void Asking_for_listed_types_reads_them_in_the_lists_order_and_spelling_and_keeps_the_mapping()
        {
            var mapping = Filled(["Story", "Bug", "Task"], ["Epic"]);

            var outcome = mapping.Resolve(LevelId.Team, ["task", "story"]);

            Assert.That(outcome, Is.TypeOf<ResolveOutcome.MappedSubset>());
            var subset = (ResolveOutcome.MappedSubset)outcome;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(subset.Types, Is.EqualTo(Values("Story", "Task")));
                Assert.That(subset.Mapping, Is.SameAs(mapping));
            }
        }

        [Test]
        public void Asking_for_a_type_a_filled_level_does_not_list_is_refused_naming_the_first_such_type()
        {
            var mapping = Filled(["Story"], ["Epic"]);

            var outcome = mapping.Resolve(LevelId.Team, ["Story", "Bug", "Task"]);

            Assert.That(outcome, Is.EqualTo(new ResolveOutcome.TypeNotMapped("Bug", LevelId.Team, ConnectionId)));
        }

        [Test]
        public void A_level_on_its_create_defaults_takes_a_type_it_does_not_list_after_the_listed_ones_and_stays_on_its_defaults()
        {
            var mapping = ConnectionMapping.WithCreateDefaults(ConnectionId, true);

            var outcome = mapping.Resolve(LevelId.Team, ["Task", "Bug"]);

            Assert.That(outcome, Is.TypeOf<ResolveOutcome.MappedSubset>());
            var subset = (ResolveOutcome.MappedSubset)outcome;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(subset.Types, Is.EqualTo(Values("Bug", "Task")));
                Assert.That(subset.Mapping, Is.Not.SameAs(mapping));
                Assert.That(subset.Mapping.TypesOn(LevelId.Team), Is.EqualTo(Values("User Story", "Bug", "Task")));
                Assert.That(subset.Mapping.TypesOn(LevelId.Portfolio), Is.EqualTo(Values("Epic")));
                Assert.That(subset.Mapping.OriginOf(LevelId.Team), Is.EqualTo(MappingOrigin.CreateDefaults));
                Assert.That(subset.Mapping.ConnectionId, Is.EqualTo(ConnectionId));
                Assert.That(mapping.TypesOn(LevelId.Team), Is.EqualTo(Values("User Story", "Bug")));
            }
        }

        [Test]
        public void A_level_lists_a_type_whatever_the_case()
        {
            var mapping = Filled(["Story"], ["Epic"]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mapping.Lists(LevelId.Team, "STORY"), Is.True);
                Assert.That(mapping.Lists(LevelId.Team, "Epic"), Is.False);
            }
        }

        [Test]
        public void The_types_on_both_levels_are_those_the_Team_level_lists_that_the_Portfolio_level_lists_too()
        {
            var mapping = Filled(["Story", "Epic", "Bug", "Feature"], ["feature", "Epic"]);

            Assert.That(mapping.TypesOnBothLevels(), Is.EqualTo(Values("Epic", "Feature")));
        }

        [Test]
        public void An_admin_is_told_of_the_types_on_both_levels_only_while_the_structure_has_a_Portfolio_level()
        {
            var mapping = Filled(["Story", "Epic"], ["Epic"]);
            var withAPortfolioLevel = OrganisationStructure.Seed(new TermPair("Team", "Teams"), new TermPair("Work Item", "Work Items"), new TermPair("Portfolio", "Portfolios"), new TermPair("Feature", "Features"));
            var withoutOne = new OrganisationStructure([
                new Level(LevelId.Team, 1, new TermPair("Team", "Teams"), new TermPair("Work Item", "Work Items")),
                new Level(new LevelId("Programme"), 2, new TermPair("Programme", "Programmes"), new TermPair("Outcome", "Outcomes")),
            ]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mapping.TypesOnBothLevelsIn(withAPortfolioLevel), Is.EqualTo(Values("Epic")));
                Assert.That(mapping.TypesOnBothLevelsIn(withoutOne), Is.Empty);
            }
        }
    }
}
