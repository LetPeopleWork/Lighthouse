using Lighthouse.Backend.Models;
using static Lighthouse.Backend.Tests.Modules.Forecasting.Contracts.ItemsOfTheOutlookTests;

namespace Lighthouse.Backend.Tests.Models
{
    [TestFixture]
    public class FeatureParentTest
    {
        private static readonly string[] Held = ["CH-1", "CH-2"];

        [Test]
        public void An_item_has_a_parent_only_when_its_parent_reference_is_not_empty_and_held()
        {
            var empty = AFeature(1, parent: string.Empty);
            var elsewhere = AFeature(2, parent: "VS-1");
            var held = AFeature(3, parent: "CH-2");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(empty.HasParentIn(Held), Is.False, "An empty parent reference is no parent.");
                Assert.That(empty.HasParentIn([string.Empty]), Is.False, "An empty reference stays no parent even when an empty one is among the held ones.");
                Assert.That(elsewhere.HasParentIn(Held), Is.False, "A parent held on another level is no parent here.");
                Assert.That(held.HasParentIn(Held), Is.True);
                Assert.That(held.HasParentIn([]), Is.False, "Nothing held means no parent.");
            }
        }
    }
}
