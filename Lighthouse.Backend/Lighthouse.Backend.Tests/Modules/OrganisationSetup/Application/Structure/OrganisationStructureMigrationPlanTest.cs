using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>What the first upgrade writes, from plain values: the levels, each used connection's types per level, and each unit's share of them.</summary>
    [TestFixture]
    public class OrganisationStructureMigrationPlanTest
    {
        private static T[] Values<T>(params T[] items) => items;

        private static readonly TerminologyWords Words = new(new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets"), new TermPair("Programme", "Programmes"), new TermPair("Outcome", "Outcomes"));

        private static WorkTrackingSystemConnection Connection(int id, WorkTrackingSystems tracker) => new() { Id = id, Name = $"Connection {id}", WorkTrackingSystem = tracker };

        private static Team Team(int id, int connectionId, params string[] types) => new() { Id = id, WorkTrackingSystemConnectionId = connectionId, WorkItemTypes = [.. types] };

        private static Portfolio Portfolio(int id, int connectionId, params string[] types) => new() { Id = id, WorkTrackingSystemConnectionId = connectionId, WorkItemTypes = [.. types] };

        [Test]
        public void The_levels_are_named_from_Terminology_and_build_the_structure()
        {
            var plan = OrganisationStructureMigrationPlan.From([], [], [], Words);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(plan.Levels, Is.EqualTo(new[]
                {
                    new PlannedLevel(LevelId.Team, 1, Words.Team, Words.WorkItem),
                    new PlannedLevel(LevelId.Portfolio, 2, Words.Portfolio!, Words.Feature!),
                }));
                Assert.That(TerminologyWords.Of(plan.TheStructure()), Is.EqualTo(Words));
                Assert.That(plan.Mappings, Is.Empty);
                Assert.That(plan.Subsets, Is.Empty);
            }
        }

        [Test]
        public void Only_a_connection_with_units_is_mapped_and_a_level_without_units_keeps_the_create_defaults()
        {
            var plan = OrganisationStructureMigrationPlan.From(
                [Team(1, 10, "Story")],
                [Portfolio(2, 20, "Epic")],
                [Connection(10, WorkTrackingSystems.Jira), Connection(20, WorkTrackingSystems.Linear), Connection(30, WorkTrackingSystems.Jira)],
                Words);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(plan.Mappings, Is.EqualTo(new[]
                {
                    new PlannedMapping(10, LevelId.Team, ["Story"], MappingOrigin.FilledFromUnits),
                    new PlannedMapping(10, LevelId.Portfolio, ["Epic"], MappingOrigin.CreateDefaults),
                    new PlannedMapping(20, LevelId.Team, [], MappingOrigin.CreateDefaults),
                    new PlannedMapping(20, LevelId.Portfolio, ["Epic"], MappingOrigin.FilledFromUnits),
                }).Using<PlannedMapping>((a, b) => a.ConnectionId == b.ConnectionId && a.Level == b.Level && a.Origin == b.Origin && a.Types.SequenceEqual(b.Types)));
                Assert.That(plan.Subsets.Select(subset => subset.Unit), Is.EqualTo(new[] { UnitId.ForTeam(1), UnitId.ForPortfolio(2) }));
            }
        }

        [Test]
        public void A_level_without_units_that_the_tracker_cannot_fill_gets_no_create_defaults()
        {
            var plan = OrganisationStructureMigrationPlan.From([Team(1, 10, "Incident")], [], [Connection(10, WorkTrackingSystems.ServiceNow)], Words);

            Assert.That(plan.Mappings.Select(mapping => (mapping.ConnectionId, mapping.Level)), Is.EqualTo(new[] { (10, LevelId.Team) }));
        }

        [Test]
        public void A_level_lists_each_type_once_in_the_order_the_units_by_number_first_read_it_spelled_as_most_units_spell_it()
        {
            var plan = OrganisationStructureMigrationPlan.From(
                [Team(3, 10, "Bug"), Team(1, 10, "story", "bug", "bug"), Team(2, 10, "Bug", "Story")],
                [],
                [Connection(10, WorkTrackingSystems.Jira)],
                Words);

            Assert.That(plan.Mappings[0].Types, Is.EqualTo(Values("story", "Bug")));
        }

        [Test]
        public void A_tie_between_spellings_goes_to_the_lowest_numbered_unit()
        {
            var plan = OrganisationStructureMigrationPlan.From(
                [Team(2, 10, "BUG"), Team(1, 10, "bug")],
                [],
                [Connection(10, WorkTrackingSystems.Jira)],
                Words);

            Assert.That(plan.Mappings[0].Types, Is.EqualTo(Values("bug")));
        }

        [Test]
        public void Each_unit_reads_its_types_in_the_lists_spelling_and_a_Jira_unit_with_none_needs_some()
        {
            var squad = Team(1, 10, "Story", "Bug");
            var other = Team(2, 10, "story");
            var empty = Team(3, 10);
            var elsewhere = Team(4, 99, "Story");
            var plan = OrganisationStructureMigrationPlan.From([squad, other, empty, elsewhere], [], [Connection(10, WorkTrackingSystems.Jira)], Words);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(plan.Subsets.Select(subset => subset.Unit), Is.EqualTo(new[] { UnitId.ForTeam(1), UnitId.ForTeam(2), UnitId.ForTeam(3) }));
                Assert.That(plan.SubsetOf(other)!.Types, Is.EqualTo(Values("Story")));
                Assert.That(plan.SubsetOf(other)!.NeedsItemTypes, Is.False);
                Assert.That(plan.SubsetOf(empty)!.Types, Is.Empty);
                Assert.That(plan.SubsetOf(empty)!.NeedsItemTypes, Is.True);
                Assert.That(plan.SubsetOf(elsewhere), Is.Null);
                Assert.That(plan.TheConnectionMappings().Single().TypesOn(LevelId.Team), Is.EqualTo(Values("Story", "Bug")));
            }
        }

        [Test]
        public void A_subset_drops_the_types_outside_the_list_and_is_applied_to_its_unit()
        {
            var mapping = ConnectionMapping.From(10, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Portfolio] = ["Epic"] });
            var programme = Portfolio(5, 10, "epic", "Initiative");

            var subset = PlannedSubset.Within(mapping, programme, WorkTrackingSystems.AzureDevOps);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subset.Unit, Is.EqualTo(UnitId.ForPortfolio(5)));
                Assert.That(subset.Types, Is.EqualTo(Values("Epic")));
                Assert.That(subset.TypesDroppedFrom(programme), Is.EqualTo(Values("Initiative")));
                Assert.That(subset.IsReadBy(programme), Is.False);
            }

            subset.ApplyTo(programme);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(programme.WorkItemTypes, Is.EqualTo(Values("Epic")));
                Assert.That(programme.NeedsItemTypes, Is.False);
                Assert.That(subset.IsReadBy(programme), Is.True);
            }
        }
    }
}
