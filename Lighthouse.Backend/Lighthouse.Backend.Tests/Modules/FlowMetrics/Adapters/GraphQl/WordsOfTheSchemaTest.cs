using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Adapters.GraphQl
{
    [TestFixture]
    public class WordsOfTheSchemaTest
    {
        [TestCase(StateCategories.Unknown, StateCategory.Unknown)]
        [TestCase(StateCategories.ToDo, StateCategory.ToDo)]
        [TestCase(StateCategories.Doing, StateCategory.Doing)]
        [TestCase(StateCategories.Done, StateCategory.Done)]
        public void A_state_category_keeps_its_meaning(StateCategories stored, StateCategory inTheSchema)
        {
            Assert.That(stored.ToSchema(), Is.EqualTo(inTheSchema));
        }

        [TestCase("none", TrendDirection.None)]
        [TestCase("up", TrendDirection.Up)]
        [TestCase("down", TrendDirection.Down)]
        [TestCase("flat", TrendDirection.Flat)]
        public void A_direction_is_read_from_its_word(string word, TrendDirection direction)
        {
            Assert.That(TrendDirections.Named(word), Is.EqualTo(direction));
        }

        [Test]
        public void A_word_that_names_no_direction_is_refused_rather_than_read_as_no_change()
        {
            Assert.That(() => TrendDirections.Named("sideways"), Throws.TypeOf<ArgumentOutOfRangeException>().With.Message.Contains("sideways"));
        }
    }
}
