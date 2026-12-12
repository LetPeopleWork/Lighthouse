using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Domain.Structure
{
    /// <summary>A level is addressed by its id, 1 for the Team level and 2 for the level above, and nothing else names it.</summary>
    [TestFixture]
    public class LevelIdTest
    {
        [Test]
        public void The_Team_level_is_1_and_the_level_above_is_2()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(LevelId.Team.ToNumber(), Is.EqualTo(1),
                    $"WHAT: the Team level has the id {LevelId.Team.ToNumber()}. WHY: every stored row names the Team level by 1. HOW: give LevelId.Team the id 1.");
                Assert.That(LevelId.Portfolio.ToNumber(), Is.EqualTo(2),
                    $"WHAT: the Portfolio level has the id {LevelId.Portfolio.ToNumber()}. WHY: every stored row names the level above the Teams by 2. HOW: give LevelId.Portfolio the id 2.");
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(99)]
        public void A_number_turned_into_a_level_and_back_is_the_same_number(int number)
        {
            Assert.That(LevelId.FromNumber(number).ToNumber(), Is.EqualTo(number),
                $"WHAT: the level of number {number} read back as {LevelId.FromNumber(number).ToNumber()}. WHY: a number is what a client sends and what a row stores. HOW: keep the id as given.");
        }

        [TestCase(0)]
        [TestCase(99)]
        [TestCase(-1)]
        public void A_number_nobody_has_names_neither_the_Team_nor_the_Portfolio_level(int number)
        {
            var level = LevelId.FromNumber(number);

            Assert.That(level, Is.Not.EqualTo(LevelId.Team).And.Not.EqualTo(LevelId.Portfolio),
                $"WHAT: the number {number} named the level {level}. WHY: only 1 and 2 name a level, and every lookup by another must answer not found. HOW: compare levels by their id alone.");
        }
    }
}
