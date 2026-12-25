using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class UnitItemsOfAnUnknownLevelTest
    {
        [Test]
        public void A_unit_that_is_neither_a_leaf_unit_nor_an_upper_unit_is_refused_by_name()
        {
            var items = new UnitItems(null!, null!);

            var refusal = Assert.Throws<ArgumentException>(() => items.All(new UnitOfAnotherKind { Id = 12 }));

            Assert.That(refusal!.Message, Does.Contain("unit 12").And.Contain(nameof(UnitOfAnotherKind)).And.Contain("neither a leaf unit nor an upper unit"));
        }

        private sealed class UnitOfAnotherKind() : Unit(Lighthouse.Backend.Models.LevelId.Team)
        {
            public override List<string> WorkItemTypes { get; set; } = [];

            public override int DoneItemsCutoffDays { get; set; }
        }
    }
}
