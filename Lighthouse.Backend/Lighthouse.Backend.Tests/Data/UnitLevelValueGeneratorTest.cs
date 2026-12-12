using Lighthouse.Backend.Data;

namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// A reference's level is filled when its row is added, as a final value: a temporary one would be thrown away at the
    /// save, and the row would no longer name the level of its unit.
    /// </summary>
    [TestFixture]
    public class UnitLevelValueGeneratorTest
    {
        [Test]
        public void It_fills_the_level_it_was_made_for_as_a_value_the_save_keeps()
        {
            var generator = new UnitLevelValueGenerator(2);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(generator.Next(null!), Is.EqualTo(2));
                Assert.That(generator.GeneratesTemporaryValues, Is.False);
            }
        }
    }
}
