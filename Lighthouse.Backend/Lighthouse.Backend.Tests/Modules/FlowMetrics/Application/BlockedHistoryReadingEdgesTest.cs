using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The edges of the in-progress read that the port test leaves open: a day that is not past consults
    /// only the open spells, a past day takes the latest of several spells an item had open, and a unit of a kind that
    /// keeps no blocked spells is refused loudly.
    /// </summary>
    public class BlockedHistoryReadingEdgesTest
    {
        private static readonly FakeLighthouseClock Clock = new(new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero));

        private static readonly DateTime Today = new(2026, 12, 14, 8, 0, 0);

        private static readonly DateTime PastDay = new(2026, 12, 10, 8, 0, 0);

        private static readonly DateTime FirstSpellStart = new(2026, 12, 8, 7, 0, 0);

        private static readonly DateTime SecondSpellStart = new(2026, 12, 9, 7, 0, 0);

        [Test]
        public void NeverReadTheLeafUnitSpells_WhenTheInProgressListIsAskedForTodayAndTheRuleDecides()
        {
            var item = new WorkItem { Id = 1, ReferenceId = "W-1", TeamId = 1, CurrentStateEnteredAt = new DateTime(2026, 11, 2, 9, 0, 0) };
            var spells = new Mock<IWorkItemBlockedTransitionRepository>();
            var items = new Mock<ILeafUnitItems>();
            var rule = new Mock<IBlockedItemService>();
            var team = new Team { Id = 1 };
            spells.Setup(repository => repository.GetOpenSpellsOfLeafUnit(1)).Returns(new Dictionary<int, WorkItemBlockedTransition> { [1] = new() { WorkItemId = 1, EnteredAt = FirstSpellStart } });
            items.Setup(service => service.InProgressOn(team, Today)).Returns([item]);
            rule.Setup(service => service.IsBlocked(item, team)).Returns(true);

            var served = LeafStrategy(spells, items, rule).InProgressAsOf(team, Today);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(served, Is.EqualTo(new[] { new BlockedItemReading(item, true, FirstSpellStart) }), "Today is read by the rule now, with the start of the open spell.");
                spells.Verify(repository => repository.GetBlockedTransitionsAt(It.IsAny<DateOnly>()), Times.Never, "WHAT: the spells of the day were read for today. WHY: only a past day is answered from spells. HOW: skip the spell reads unless the day is past.");
                spells.Verify(repository => repository.GetWorkItemIdsWithBlockedHistory(It.IsAny<IReadOnlyCollection<int>>()), Times.Never, "WHAT: the spell history was looked up for today. WHY: only a past day is answered from spells. HOW: skip the history lookup unless the day is past.");
            }
        }

        [Test]
        public void NeverReadTheUpperUnitSpells_WhenTheInProgressListIsAskedForTodayAndTheRuleDecides()
        {
            var item = new Feature { Id = 1, ReferenceId = "F-1" };
            var spells = new Mock<IFeatureBlockedTransitionRepository>();
            var items = new Mock<IUpperUnitItems>();
            var rule = new Mock<IBlockedItemService>();
            var portfolio = new Portfolio { Id = 1 };
            items.Setup(service => service.InProgressOn(portfolio, Today)).Returns([item]);
            rule.Setup(service => service.IsBlocked(item, portfolio)).Returns(true);
            spells.Setup(repository => repository.GetOpenSpellsForPortfolio(1)).Returns(new Dictionary<int, FeatureBlockedTransition> { [1] = new() { FeatureId = 1, PortfolioId = 1, EnteredAt = FirstSpellStart } });

            var served = UpperStrategy(spells, items, rule).InProgressAsOf(portfolio, Today);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(served, Is.EqualTo(new[] { new BlockedItemReading(item, true, FirstSpellStart) }), "Today is read by the rule now, with the start of the open spell.");
                spells.Verify(repository => repository.GetBlockedTransitionsAt(It.IsAny<int>(), It.IsAny<DateOnly>()), Times.Never, "WHAT: the spells of the day were read for today. WHY: only a past day is answered from spells. HOW: skip the spell reads unless the day is past.");
                spells.Verify(repository => repository.GetFeatureIdsWithBlockedHistory(It.IsAny<int>(), It.IsAny<IReadOnlyCollection<int>>()), Times.Never, "WHAT: the spell history was looked up for today. WHY: only a past day is answered from spells. HOW: skip the history lookup unless the day is past.");
            }
        }

        [Test]
        public void TakeTheLatestSpellOfAnItem_WhenALeafUnitItemHasSeveralSpellsOpenOnAPastDay()
        {
            var item = new WorkItem { Id = 1, ReferenceId = "W-1", TeamId = 1 };
            var spells = new Mock<IWorkItemBlockedTransitionRepository>();
            var items = new Mock<ILeafUnitItems>();
            var team = new Team { Id = 1 };
            items.Setup(service => service.InProgressOn(team, PastDay)).Returns([item]);
            spells.Setup(repository => repository.GetBlockedTransitionsAt(new DateOnly(2026, 12, 10))).Returns(
            [
                new WorkItemBlockedTransition { WorkItemId = 1, EnteredAt = SecondSpellStart },
                new WorkItemBlockedTransition { WorkItemId = 1, EnteredAt = FirstSpellStart },
            ]);
            spells.Setup(repository => repository.GetWorkItemIdsWithBlockedHistory(It.IsAny<IReadOnlyCollection<int>>())).Returns([1]);

            var served = LeafStrategy(spells, items, new Mock<IBlockedItemService>()).InProgressAsOf(team, PastDay);

            Assert.That(served, Is.EqualTo(new[] { new BlockedItemReading(item, true, SecondSpellStart) }), "WHAT: the blocked-since was not the start of the latest spell. WHY: an item unblocked and blocked again on one day ends that day in the later block. HOW: take the latest start per item, whatever order the rows come in.");
        }

        [Test]
        public void TakeTheLatestSpellOfAnItem_WhenAnUpperUnitItemHasSeveralSpellsOpenOnAPastDay()
        {
            var item = new Feature { Id = 1, ReferenceId = "F-1" };
            var spells = new Mock<IFeatureBlockedTransitionRepository>();
            var items = new Mock<IUpperUnitItems>();
            var portfolio = new Portfolio { Id = 1 };
            items.Setup(service => service.InProgressOn(portfolio, PastDay)).Returns([item]);
            spells.Setup(repository => repository.GetBlockedTransitionsAt(1, new DateOnly(2026, 12, 10))).Returns(
            [
                new FeatureBlockedTransition { FeatureId = 1, PortfolioId = 1, EnteredAt = FirstSpellStart },
                new FeatureBlockedTransition { FeatureId = 1, PortfolioId = 1, EnteredAt = SecondSpellStart },
            ]);
            spells.Setup(repository => repository.GetFeatureIdsWithBlockedHistory(1, It.IsAny<IReadOnlyCollection<int>>())).Returns([1]);

            var served = UpperStrategy(spells, items, new Mock<IBlockedItemService>()).InProgressAsOf(portfolio, PastDay);

            Assert.That(served, Is.EqualTo(new[] { new BlockedItemReading(item, true, SecondSpellStart) }), "WHAT: the blocked-since was not the start of the latest spell. WHY: an item unblocked and blocked again on one day ends that day in the later block. HOW: take the latest start per item, whatever order the rows come in.");
        }

        [Test]
        public void RefuseAUnitOfAKindThatKeepsNoBlockedSpells_NamingTheKindAndTheFix()
        {
            var query = new BlockedHistoryQuery(
                LeafStrategy(new Mock<IWorkItemBlockedTransitionRepository>(), new Mock<ILeafUnitItems>(), new Mock<IBlockedItemService>()),
                UpperStrategy(new Mock<IFeatureBlockedTransitionRepository>(), new Mock<IUpperUnitItems>(), new Mock<IBlockedItemService>()),
                new Mock<IBlockedCountSnapshotRepository>().Object,
                NullLogger<BlockedHistoryQuery>.Instance);

            var refusal = Assert.Throws<ArgumentException>(() => query.BlockedItemsAt(new UnitOfAnotherKind(), new DateOnly(2026, 12, 10)));

            Assert.That(refusal!.Message, Does.Contain(nameof(UnitOfAnotherKind)).And.Contain("neither a leaf unit nor an upper unit").And.Contain("ask with a Team or a Portfolio"));
        }

        private static LeafUnitBlockedHistory LeafStrategy(Mock<IWorkItemBlockedTransitionRepository> spells, Mock<ILeafUnitItems> items, Mock<IBlockedItemService> rule)
            => new(spells.Object, rule.Object, items.Object, new Mock<IWorkItemRepository>().Object, Clock);

        private static UpperUnitBlockedHistory UpperStrategy(Mock<IFeatureBlockedTransitionRepository> spells, Mock<IUpperUnitItems> items, Mock<IBlockedItemService> rule)
            => new(spells.Object, rule.Object, items.Object, Clock);

        private sealed class UnitOfAnotherKind() : Unit(Lighthouse.Backend.Models.LevelId.Team)
        {
            public override List<string> WorkItemTypes { get; set; } = [];

            public override int DoneItemsCutoffDays { get; set; }
        }
    }
}
