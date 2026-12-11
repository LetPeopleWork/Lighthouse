using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Domain.Structure
{
    /// <summary>A level is addressed by a number, 1 for the Team level and 2 for the level above; its stored key is another name for the same level.</summary>
    [TestFixture]
    public class LevelIdTest
    {
        [TestCase(1, "Team")]
        [TestCase(2, "Portfolio")]
        public void A_number_turned_into_a_level_and_back_is_the_same_number(int number, string key)
        {
            var level = LevelId.FromNumber(number);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(level.Key, Is.EqualTo(key),
                    $"WHAT: level {number} has the key {level.Key}. WHY: the stored keys stay Team and Portfolio. HOW: map 1 to the Team key and 2 to the Portfolio key.");
                Assert.That(level.ToNumber(), Is.EqualTo(number),
                    $"WHAT: the level of key {level.Key} has the number {level.ToNumber()}, not {number}. WHY: a number is what a client sends back. HOW: map the Team key to 1 and the Portfolio key to 2.");
            }
        }

        [TestCase(0)]
        [TestCase(99)]
        [TestCase(-1)]
        public void A_number_nobody_has_gives_a_key_no_level_has_and_no_number_back(int number)
        {
            var level = LevelId.FromNumber(number);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(level, Is.Not.EqualTo(LevelId.Team).And.Not.EqualTo(LevelId.Portfolio),
                    $"WHAT: the number {number} named the level of key {level.Key}. WHY: only 1 and 2 name a level, and every lookup by key must answer not found for any other. HOW: give a key that is neither Team nor Portfolio.");
                var refusal = Assert.Throws<InvalidOperationException>(() => level.ToNumber());
                Assert.That(refusal.Message, Does.Contain($"'{level.Key}'").And.Contain("LevelId.FromNumber"),
                    $"WHAT: the refusal read {refusal.Message}. WHY: the caller must learn which key has no number and how to name a level. HOW: name the key and the constructors.");
            }
        }
    }
}
