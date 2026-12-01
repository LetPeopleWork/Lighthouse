using System.Linq.Expressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application
{
    /// <summary>Once the levels exist, the eight words that name them are read from the levels, and Terminology refuses to change them.</summary>
    [TestFixture]
    public class TerminologyServiceWithLevelsTest
    {
        private static readonly string[] TheEightKeys = ["team", "teams", "workItem", "workItems", "portfolio", "portfolios", "feature", "features"];
        private static readonly string[] TheRefusedKeys = ["features", "team"];
        private static readonly string[] TheLevelWordsAfterTheTeam = ["Crews", "Job", "Jobs", "Fleet", "Fleets", "Voyage", "Voyages"];

        private List<TerminologyEntry> rows = null!;
        private Mock<IRepository<TerminologyEntry>> repository = null!;
        private Mock<IOrganisationStructureStore> structureStore = null!;

        [SetUp]
        public void SetUp()
        {
            rows = [.. TheEightKeys.Select((key, index) => new TerminologyEntry { Id = index + 1, Key = key, Value = $"Row {key}", DefaultValue = $"Default {key}" })];
            repository = new Mock<IRepository<TerminologyEntry>>();
            repository.Setup(r => r.GetAll()).Returns(() => rows);
            repository.Setup(r => r.GetByPredicate(It.IsAny<Expression<Func<TerminologyEntry, bool>>>()))
                .Returns((Expression<Func<TerminologyEntry, bool>> predicate) => rows.SingleOrDefault(predicate.Compile()));
            structureStore = new Mock<IOrganisationStructureStore>();
        }

        private static OrganisationStructure Levels()
            => OrganisationStructure.Seed(new TermPair("Crew", "Crews"), new TermPair("Job", "Jobs"), new TermPair("Fleet", "Fleets"), new TermPair("Voyage", "Voyages"));

        private void TheLevelsAre(OrganisationStructure? structure)
            => structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync(structure);

        [Test]
        public void The_level_words_are_answered_from_the_levels_in_row_order_and_other_rows_as_they_are()
        {
            TheLevelsAre(Levels());
            rows.Add(new TerminologyEntry { Id = 0, Key = "wip", Value = "Load", DefaultValue = "WIP" });
            rows[0].Value = " ";

            var answered = new TerminologyService(repository.Object, structureStore.Object).GetAll().ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answered.Select(entry => entry.Key), Is.EqualTo(TheEightKeys.Prepend("wip")));
                Assert.That(answered[0].Value, Is.EqualTo("Load"));
                Assert.That(answered[1].Value, Is.EqualTo("Crew"), "an empty row is answered with the word its level holds, so a rename of the level shows");
                Assert.That(answered[1].DefaultValue, Is.EqualTo("Default team"));
                Assert.That(answered.Skip(2).Select(entry => entry.Value), Is.EqualTo(TheLevelWordsAfterTheTeam));
                Assert.That(answered.Select(entry => entry.NamesALevel), Is.EqualTo(TheEightKeys.Select(_ => true).Prepend(false)));
            }
        }

        [Test]
        public void Before_the_levels_exist_the_rows_answer_for_themselves()
        {
            TheLevelsAre(null);

            var answered = new TerminologyService(repository.Object, structureStore.Object).GetAll().ToList();

            Assert.That(answered.Select(entry => entry.Value), Is.EqualTo(TheEightKeys.Select(key => $"Row {key}")));
        }

        [Test]
        public async Task An_update_holding_words_that_name_a_level_is_refused_naming_them_and_saves_nothing()
        {
            TheLevelsAre(Levels());

            var outcome = await new TerminologyService(repository.Object, structureStore.Object).UpdateTerminology(
                [new TerminologyEntry { Key = "features", Value = "Outcomes" }, new TerminologyEntry { Key = "wip", Value = "Load" }, new TerminologyEntry { Key = "team", Value = "Squad" }]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.InstanceOf<TerminologyUpdateOutcome.KeysNameALevel>());
                Assert.That((outcome as TerminologyUpdateOutcome.KeysNameALevel)?.Keys, Is.EqualTo(TheRefusedKeys));
                Assert.That(rows.Select(row => row.Value), Is.EqualTo(TheEightKeys.Select(key => $"Row {key}")));
                repository.Verify(r => r.Save(), Times.Never);
                structureStore.Verify(store => store.Save(It.IsAny<OrganisationStructure>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public async Task Before_the_levels_exist_an_update_writes_only_the_rows()
        {
            TheLevelsAre(null);

            var outcome = await new TerminologyService(repository.Object, structureStore.Object).UpdateTerminology([new TerminologyEntry { Key = "team", Value = "Squad" }]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.InstanceOf<TerminologyUpdateOutcome.Updated>());
                Assert.That(rows[0].Value, Is.EqualTo("Squad"));
                structureStore.Verify(store => store.Save(It.IsAny<OrganisationStructure>(), It.IsAny<CancellationToken>()), Times.Never);
                repository.Verify(r => r.Save(), Times.Once);
            }
        }
    }
}
