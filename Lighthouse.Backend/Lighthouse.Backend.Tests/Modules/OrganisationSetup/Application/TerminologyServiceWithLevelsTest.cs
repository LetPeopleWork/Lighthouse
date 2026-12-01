using System.Linq.Expressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application
{
    /// <summary>Once the levels exist, the eight words that name them are read from and written to the levels as well as their rows.</summary>
    [TestFixture]
    public class TerminologyServiceWithLevelsTest
    {
        private static readonly string[] TheEightKeys = ["team", "teams", "workItem", "workItems", "portfolio", "portfolios", "feature", "features"];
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
        public async Task An_update_writes_the_row_and_renames_the_level()
        {
            TheLevelsAre(Levels());
            OrganisationStructure? saved = null;
            structureStore.Setup(store => store.Save(It.IsAny<OrganisationStructure>(), It.IsAny<CancellationToken>()))
                .Callback<OrganisationStructure, CancellationToken>((structure, _) => saved = structure).Returns(Task.CompletedTask);

            await new TerminologyService(repository.Object, structureStore.Object).UpdateTerminology([new TerminologyEntry { Key = "team", Value = "Squad" }]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows[0].Value, Is.EqualTo("Squad"));
                Assert.That(saved, Is.Not.Null);
                Assert.That(TerminologyWords.Of(saved!).Team, Is.EqualTo(new TermPair("Squad", "Crews")));
                Assert.That(TerminologyWords.Of(saved!).Feature, Is.EqualTo(new TermPair("Voyage", "Voyages")));
                repository.Verify(r => r.Save(), Times.Once);
            }
        }

        [Test]
        public async Task Before_the_levels_exist_an_update_writes_only_the_rows()
        {
            TheLevelsAre(null);

            await new TerminologyService(repository.Object, structureStore.Object).UpdateTerminology([new TerminologyEntry { Key = "team", Value = "Squad" }]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows[0].Value, Is.EqualTo("Squad"));
                structureStore.Verify(store => store.Save(It.IsAny<OrganisationStructure>(), It.IsAny<CancellationToken>()), Times.Never);
                repository.Verify(r => r.Save(), Times.Once);
            }
        }

        [Test]
        public async Task An_update_that_would_leave_a_level_without_a_word_is_refused_and_saves_nothing()
        {
            TheLevelsAre(Levels());
            rows[0].DefaultValue = "";

            await Assert.ThatAsync(() => new TerminologyService(repository.Object, structureStore.Object).UpdateTerminology([new TerminologyEntry { Key = "team", Value = "" }]), Throws.InvalidOperationException.With.Message.Contains("Renaming the levels from Terminology was refused").And.Message.Contains("UnitSingular").And.Message.Contains("start the application again so the Terminology seeder restores it"));

            using (Assert.EnterMultipleScope())
            {
                structureStore.Verify(store => store.Save(It.IsAny<OrganisationStructure>(), It.IsAny<CancellationToken>()), Times.Never);
                repository.Verify(r => r.Save(), Times.Never);
            }
        }
    }
}
