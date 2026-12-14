using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Contracts
{
    /// <summary>
    /// Where a level sits, counted from the leaf units, and how two places compare. Every rule that asks whether a
    /// level is the leaf level, right above it or above another level asks this type.
    /// </summary>
    [TestFixture]
    public class LevelPositionTest
    {
        [Test]
        public void A_place_below_the_leaf_level_is_refused_naming_the_place_given()
        {
            var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => LevelPosition.At(0));

            Assert.That(refusal!.Message, Does.Contain("place 1 or higher").And.Contain("but place 0 was given"));
        }

        [TestCase(1, true, false)]
        [TestCase(2, false, true)]
        [TestCase(3, false, false)]
        public void Only_place_1_is_the_leaf_and_only_place_2_is_right_above_it(int place, bool leaf, bool rightAboveTheLeaf)
        {
            var position = LevelPosition.At(place);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(position.Place, Is.EqualTo(place));
                Assert.That(position.IsLeaf, Is.EqualTo(leaf));
                Assert.That(position.IsRightAboveTheLeaf, Is.EqualTo(rightAboveTheLeaf));
            }
        }

        [TestCase(3, 2, true)]
        [TestCase(2, 2, false)]
        [TestCase(2, 3, false)]
        public void A_level_is_above_another_only_on_a_higher_place(int place, int other, bool above)
        {
            Assert.That(LevelPosition.At(place).IsAbove(LevelPosition.At(other)), Is.EqualTo(above));
        }

        [Test]
        public void Asking_whether_a_level_is_above_no_position_is_a_programming_error()
        {
            Assert.Throws<ArgumentNullException>(() => LevelPosition.At(2).IsAbove(null!));
        }

        [TestCase(2, 3, -1)]
        [TestCase(3, 3, 0)]
        [TestCase(4, 3, 1)]
        public void Positions_order_by_their_place(int place, int other, int sign)
        {
            Assert.That(Math.Sign(LevelPosition.At(place).CompareTo(LevelPosition.At(other))), Is.EqualTo(sign));
        }

        [Test]
        public void A_position_orders_after_no_position()
        {
            Assert.That(LevelPosition.At(1).CompareTo(null), Is.EqualTo(1));
        }

        [TestCase(2, 3, true, false, true, false)]
        [TestCase(3, 3, false, false, true, true)]
        [TestCase(4, 3, false, true, false, true)]
        public void The_comparison_operators_follow_the_place(int place, int other, bool less, bool greater, bool lessOrEqual, bool greaterOrEqual)
        {
            var left = LevelPosition.At(place);
            var right = LevelPosition.At(other);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(left < right, Is.EqualTo(less));
                Assert.That(left > right, Is.EqualTo(greater));
                Assert.That(left <= right, Is.EqualTo(lessOrEqual));
                Assert.That(left >= right, Is.EqualTo(greaterOrEqual));
            }
        }

        [Test]
        public void No_position_orders_before_any_position_and_level_with_another_one()
        {
            LevelPosition none = null!;
            LevelPosition alsoNone = null!;
            var leaf = LevelPosition.At(1);

#pragma warning disable NUnit2043 // These rows test the comparison operators themselves; a constraint would compare through CompareTo instead.
            using (Assert.EnterMultipleScope())
            {
                Assert.That(none < leaf, Is.True);
                Assert.That(none >= leaf, Is.False);
                Assert.That(leaf > none, Is.True);
                Assert.That(none <= alsoNone, Is.True);
                Assert.That(none >= alsoNone, Is.True);
                Assert.That(none > alsoNone, Is.False);
            }
#pragma warning restore NUnit2043
        }

        [Test]
        public void A_position_reads_as_its_place()
        {
            Assert.That(LevelPosition.At(3).ToString(), Is.EqualTo("place 3"));
        }
    }
}
