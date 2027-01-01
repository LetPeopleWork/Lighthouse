using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Units
{
    /// <summary>A unit's item types narrowed to what its connection maps to its level, on a save and on a check.</summary>
    [TestFixture]
    public class UnitItemTypesTest
    {
        private static T[] Values<T>(params T[] items) => items;

        private const int ConnectionId = 7;

        private Mock<IConnectionMappingStore> mappingStore = null!;
        private Mock<IConnectionReader> connections = null!;
        private Mock<IOrganisationStructureStore> structureStore = null!;

        [SetUp]
        public void SetUp()
        {
            mappingStore = new Mock<IConnectionMappingStore>();
            connections = new Mock<IConnectionReader>();
            structureStore = new Mock<IOrganisationStructureStore>();
            connections.Setup(reader => reader.Find(ConnectionId))
                .Returns(new WorkTrackingSystemConnection { Id = ConnectionId, Name = "Our Jira", WorkTrackingSystem = WorkTrackingSystems.Jira });
        }

        private UnitItemTypes Subject() => new(mappingStore.Object, connections.Object, structureStore.Object);

        private static Team Team(params string[] types) => new() { Id = 3, WorkTrackingSystemConnectionId = ConnectionId, WorkItemTypes = [.. types] };

        private static ConnectionMapping Filled(params string[] teamTypes)
            => ConnectionMapping.From(ConnectionId, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = teamTypes, [LevelId.Portfolio] = ["Epic"] });

        private void MappingIs(ConnectionMapping mapping)
        {
            mappingStore.Setup(store => store.ForConnection(ConnectionId, It.IsAny<CancellationToken>())).ReturnsAsync(mapping);
            mappingStore.Setup(store => store.Peek(ConnectionId, It.IsAny<CancellationToken>())).ReturnsAsync(mapping);
        }

        [Test]
        public async Task A_unit_on_an_unknown_connection_is_left_as_it_is()
        {
            var unit = new Team { Id = 3, WorkTrackingSystemConnectionId = 99, WorkItemTypes = ["anything"] };

            var refusal = await Subject().NarrowToItsLevel(unit, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Is.Null);
                Assert.That(unit.WorkItemTypes, Is.EqualTo(Values("anything")));
                mappingStore.VerifyNoOtherCalls();
            }
        }

        [Test]
        public async Task A_save_reads_the_listed_types_in_the_lists_spelling_and_stages_nothing_it_did_not_widen()
        {
            MappingIs(Filled("Story", "Bug"));
            var unit = Team("bug");
            unit.NeedsItemTypes = true;

            var refusal = await Subject().NarrowToItsLevel(unit, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Is.Null);
                Assert.That(unit.WorkItemTypes, Is.EqualTo(Values("Bug")));
                Assert.That(unit.WorkItemTypesAsWritten, Is.EqualTo(Values("Bug")));
                Assert.That(unit.NeedsItemTypes, Is.False);
                mappingStore.Verify(store => store.Stage(It.IsAny<ConnectionMapping>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public async Task A_save_that_widens_a_level_on_its_create_defaults_stages_the_widened_list()
        {
            MappingIs(ConnectionMapping.WithCreateDefaults(ConnectionId, true));
            var unit = Team("Task");

            var refusal = await Subject().NarrowToItsLevel(unit, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Is.Null);
                Assert.That(unit.WorkItemTypes, Is.EqualTo(Values("Task")));
                mappingStore.Verify(store => store.Stage(It.Is<ConnectionMapping>(mapping => mapping.Lists(LevelId.Team, "Task")), It.IsAny<CancellationToken>()), Times.Once);
            }
        }

        [Test]
        public async Task A_check_reads_without_staging_even_when_it_widens()
        {
            MappingIs(ConnectionMapping.WithCreateDefaults(ConnectionId, true));
            var unit = Team("Task");

            var refusal = await Subject().Validate(unit, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Is.Null);
                Assert.That(unit.WorkItemTypes, Is.EqualTo(Values("Task")));
                mappingStore.Verify(store => store.ForConnection(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
                mappingStore.Verify(store => store.Stage(It.IsAny<ConnectionMapping>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public async Task A_Jira_unit_left_with_no_types_is_marked_as_needing_some()
        {
            MappingIs(Filled("Story"));
            var unit = Team();

            await Subject().NarrowToItsLevel(unit, CancellationToken.None);

            Assert.That(unit.NeedsItemTypes, Is.True);
        }

        [Test]
        public async Task A_type_the_level_does_not_list_is_refused_in_the_organisations_word_for_the_level()
        {
            MappingIs(Filled("Story"));
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>()))
                .ReturnsAsync(OrganisationStructure.Seed(new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets"), new TermPair("Programme", "Programmes"), new TermPair("Outcome", "Outcomes")));
            var unit = Team("Story", "Bug");

            var refusal = await Subject().NarrowToItsLevel(unit, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Is.EqualTo(new UnitSaveOutcome.ItemTypeNotMapped("Bug", "Squad", "Our Jira")));
                Assert.That(unit.WorkItemTypes, Is.EqualTo(Values("Story", "Bug")));
            }
        }

        [Test]
        public async Task A_refusal_on_a_level_the_structure_no_longer_holds_names_it_as_a_unit()
        {
            MappingIs(Filled("Story"));
            var structure = OrganisationStructure.Seed(new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets"), new TermPair("Programme", "Programmes"), new TermPair("Outcome", "Outcomes"));
            structure.RemoveLevelAbove(0);
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync(structure);
            var portfolio = new Portfolio { Id = 4, WorkTrackingSystemConnectionId = ConnectionId, WorkItemTypes = ["Initiative"] };

            var refusal = await Subject().Validate(portfolio, CancellationToken.None);

            Assert.That(refusal, Is.EqualTo(new UnitSaveOutcome.ItemTypeNotMapped("Initiative", "unit", "Our Jira")));
        }

        [Test]
        public async Task Before_the_structure_is_stored_a_refusal_names_the_levels_as_the_reach_does()
        {
            MappingIs(Filled("Story"));
            var portfolio = new Portfolio { Id = 4, WorkTrackingSystemConnectionId = ConnectionId, WorkItemTypes = ["Initiative"] };

            var teamRefusal = await Subject().Validate(Team("Bug"), CancellationToken.None);
            var portfolioRefusal = await Subject().Validate(portfolio, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teamRefusal, Is.EqualTo(new UnitSaveOutcome.ItemTypeNotMapped("Bug", "Team", "Our Jira")));
                Assert.That(portfolioRefusal, Is.EqualTo(new UnitSaveOutcome.ItemTypeNotMapped("Initiative", "Portfolio", "Our Jira")));
            }
        }
    }
}
